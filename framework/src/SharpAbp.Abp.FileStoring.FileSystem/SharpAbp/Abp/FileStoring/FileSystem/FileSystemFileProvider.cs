using Microsoft.Extensions.Logging;
using Polly;
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.IO;
using Volo.Abp.MultiTenancy;

namespace SharpAbp.Abp.FileStoring.FileSystem
{
    [ExposeKeyedService<IFileProvider>(FileSystemFileProviderConfigurationNames.ProviderName)]
    public class FileSystemFileProvider : FileProviderBase, ITransientDependency
    {
        private const int UnixFileExistsErrorCode = 17; // EEXIST on Unix

        [DllImport("libc", EntryPoint = "link", SetLastError = true)]
        private static extern int Link(string oldPath, string newPath);

        protected ILogger Logger { get; }
        protected IFilePathCalculator FilePathCalculator { get; }
        public FileSystemFileProvider(
            ILogger<FileSystemFileProvider> logger,
            ICurrentTenant currentTenant,
            IFilePathCalculator filePathCalculator)
        {
            Logger = logger;
            FilePathCalculator = filePathCalculator;
        }

        public override string Provider => FileSystemFileProviderConfigurationNames.ProviderName;

        public override async Task<string> SaveAsync(FileProviderSaveArgs args)
        {
            var filePath = FilePathCalculator.Calculate(args);
            var sourceStream = args.FileStream!;
            var initialPosition = sourceStream.CanSeek ? sourceStream.Position : 0;

            Logger.LogDebug("Saving file to file system. File: {FilePath}", filePath);

            var alreadyExistsMessage = $"Saving File '{args.FileId}' already exists in the container '{args.ContainerName}'! Set {nameof(args.OverrideExisting)} if it should be overwritten.";
            if (!args.OverrideExisting && await ExistsAsync(filePath))
            {
                throw new FileAlreadyExistsException(alreadyExistsMessage);
            }

            var directoryPath = Path.GetDirectoryName(filePath);
            if (string.IsNullOrEmpty(directoryPath))
            {
                throw new ArgumentException("The file path must have a parent directory.", nameof(args));
            }
            DirectoryHelper.CreateIfNotExists(directoryPath);

            async Task SaveFileAsync()
            {
                var stagingPath = Path.Combine(directoryPath, $".sharpabp-{Guid.NewGuid():N}.tmp");
                var stagingCreated = false;
                try
                {
                    if (sourceStream.CanSeek)
                    {
                        sourceStream.Position = initialPosition;
                    }
                    using (var fileStream = File.Open(stagingPath, FileMode.CreateNew, FileAccess.Write))
                    {
                        stagingCreated = true;
                        await sourceStream.CopyToAsync(fileStream, args.CancellationToken);
                        await fileStream.FlushAsync(args.CancellationToken);
                    }

                    args.CancellationToken.ThrowIfCancellationRequested();
                    if (args.OverrideExisting && File.Exists(filePath))
                    {
                        File.Replace(stagingPath, filePath, null);
                    }
                    else if (!args.OverrideExisting)
                    {
                        PublishNewFile(stagingPath, filePath, alreadyExistsMessage);
                    }
                    else
                    {
                        try
                        {
                            File.Move(stagingPath, filePath);
                        }
                        catch (IOException) when (File.Exists(filePath))
                        {
                            File.Replace(stagingPath, filePath, null);
                        }
                    }
                }
                catch (IOException ex)
                {
                    Logger.LogError(ex, "Failed to save file '{FileId}' to file system. Path: {FilePath}", args.FileId, filePath);
                    throw;
                }
                finally
                {
                    if (stagingCreated)
                    {
                        try
                        {
                            File.Delete(stagingPath);
                        }
                        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                        {
                            Logger.LogWarning(ex, "Failed to remove staging file. Path: {StagingPath}", stagingPath);
                        }
                    }
                }
            }

            if (sourceStream.CanSeek)
            {
                await Policy.Handle<IOException>()
                    .WaitAndRetryAsync(
                        2,
                        retryCount => TimeSpan.FromSeconds(retryCount))
                    .ExecuteAsync(_ => SaveFileAsync(), args.CancellationToken);
            }
            else
            {
                await SaveFileAsync();
            }

            Logger.LogInformation("Successfully saved file '{FileId}' to file system. Path: {FilePath}", args.FileId, filePath);
            return args.FileId;
        }

        public override Task<bool> DeleteAsync(FileProviderDeleteArgs args)
        {
            var filePath = FilePathCalculator.Calculate(args);
            Logger.LogDebug("Deleting file from file system. File: {FilePath}", filePath);
            
            var result = FileHelper.DeleteIfExists(filePath);
            
            if (result)
            {
                Logger.LogInformation("Successfully deleted file from file system. File: {FilePath}", filePath);
            }
            
            return Task.FromResult(result);
        }

        public override Task<bool> ExistsAsync(FileProviderExistsArgs args)
        {
            var filePath = FilePathCalculator.Calculate(args);
            Logger.LogDebug("Checking file existence in file system. File: {FilePath}", filePath);
            return ExistsAsync(filePath);
        }

        public override async Task<bool> DownloadAsync(FileProviderDownloadArgs args)
        {
            var filePath = FilePathCalculator.Calculate(args);
            Logger.LogDebug("Downloading file from file system. File: {FilePath}", filePath);

            if (!File.Exists(filePath))
            {
                Logger.LogWarning("File not found in file system. File: {FilePath}", filePath);
                return false;
            }

            return await Policy.Handle<IOException>()
                .WaitAndRetryAsync(2, retryCount => TimeSpan.FromSeconds(retryCount))
                .ExecuteAsync(async () =>
                {
                    try
                    {
                        using var fileStream = File.OpenRead(filePath);
                        await TryWriteToFileAsync(fileStream, args.Path, args.CancellationToken);
                        Logger.LogInformation("Successfully downloaded file from file system. Source: {SourcePath}, Destination: {DestinationPath}", 
                            filePath, args.Path);
                        return true;
                    }
                    catch (IOException ex)
                    {
                        Logger.LogError(ex, "Failed to download file '{FileId}' from file system. Source: {SourcePath}, Destination: {DestinationPath}", 
                            args.FileId, filePath, args.Path);
                        throw;
                    }
                });
        }

        public override async Task<Stream?> GetOrNullAsync(FileProviderGetArgs args)
        {
            var filePath = FilePathCalculator.Calculate(args);
            Logger.LogDebug("Getting file from file system. File: {FilePath}", filePath);
            
            if (!File.Exists(filePath))
            {
                Logger.LogWarning("File not found in file system. File: {FilePath}", filePath);
                return null;
            }

            return await Policy.Handle<IOException>()
                .WaitAndRetryAsync(2, retryCount => TimeSpan.FromSeconds(retryCount))
                .ExecuteAsync(async () =>
                {
                    try
                    {
                        using var fileStream = File.OpenRead(filePath);
                        var result = await TryCopyToMemoryStreamAsync(fileStream, args.CancellationToken);
                        Logger.LogDebug("Successfully retrieved file from file system. File: {FilePath}", filePath);
                        return result;
                    }
                    catch (IOException ex)
                    {
                        Logger.LogError(ex, "Failed to get file '{FileId}' from file system. Path: {FilePath}", args.FileId, filePath);
                        throw;
                    }
                });
        }

        public override async Task<string> GetAccessUrlAsync(FileProviderAccessArgs args)
        {
            if (!args.Configuration.HttpAccess)
            {
                Logger.LogDebug("HTTP access is disabled for file system provider");
                return string.Empty;
            }

            var configuration = args.Configuration.GetFileSystemConfiguration();
            var filePath = FilePathCalculator.Calculate(args);
            var relativePath = FilePathCalculator.CalculateRelativePath(args);
            
            if (args.CheckFileExist && !await ExistsAsync(filePath))
            {
                Logger.LogWarning("File not found when generating access URL. File: {FilePath}", filePath);
                return string.Empty;
            }

            var accessUrl = BuildAccessUrl(configuration, relativePath);
            Logger.LogDebug("Generated access URL for file. File: {FilePath}, URL: {AccessUrl}", filePath, accessUrl);
            return accessUrl;
        }


        protected virtual Task<bool> ExistsAsync(string filePath)
        {
            return Task.FromResult(File.Exists(filePath));
        }

        private static void PublishNewFile(string stagingPath, string filePath, string alreadyExistsMessage)
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                // File.Move checks that the destination does not exist before renaming, so two concurrent
                // creates can both pass the check on Unix. A hard link fails atomically with EEXIST instead.
                if (Link(stagingPath, filePath) == 0)
                {
                    return;
                }

                if (Marshal.GetLastWin32Error() == UnixFileExistsErrorCode || File.Exists(filePath))
                {
                    throw new FileAlreadyExistsException(alreadyExistsMessage);
                }
            }

            try
            {
                File.Move(stagingPath, filePath);
            }
            catch (IOException) when (File.Exists(filePath))
            {
                throw new FileAlreadyExistsException(alreadyExistsMessage);
            }
        }

        protected virtual string BuildAccessUrl(FileSystemFileProviderConfiguration configuration, string relativePath)
        {
            var accessUrl = $"{configuration.HttpServer.EnsureEndsWith('/')}{relativePath.TrimStart('/')}";
            return accessUrl;
        }
    }
}
