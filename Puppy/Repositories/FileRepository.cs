using Minio;
using Minio.DataModel.Args;
using Minio.Exceptions;
using Puppy.Config;
using Puppy.Repositories.Interfaces;
using static System.Guid;

namespace Puppy.Repositories
{
    public class FileRepository : IFileRepository
    {
        private const string BucketName = "puppy";
        private readonly IMinioClient _minioClient;

        public FileRepository(IConfiguration configuration)
        {
            var storageConfig = configuration.GetSection("Minio").Get<MinioStorageConfig>()
                                ?? throw new InvalidOperationException("Minio configuration section is missing");
            _minioClient = new MinioClient()
                .WithEndpoint(storageConfig.Endpoint)
                .WithCredentials(storageConfig.AccessKey, storageConfig.SecretKey)
                .WithSSL(storageConfig.UseSSL)
                .Build();
        }

        public async Task<string> SaveFile(IFormFile file)
        {
            var myUuid = NewGuid();
            var fileName = myUuid + "." + file.ContentType.Split("/")[1];
            await using var stream = file.OpenReadStream();
            var uploadFile = await UploadFileToStorage(stream, fileName);
            return uploadFile ? fileName : "";
        }

        public async Task<Stream> GetFile(string fileName)
        {
            return await DownloadFileFromStorage(fileName);
        }

        private async Task EnsureBucketExists()
        {
            var exists = await _minioClient.BucketExistsAsync(new BucketExistsArgs().WithBucket(BucketName));
            if (!exists)
            {
                await _minioClient.MakeBucketAsync(new MakeBucketArgs().WithBucket(BucketName));
            }
        }

        private async Task<bool> UploadFileToStorage(Stream fileStream, string fileName)
        {
            const string contentType = "application/octet-stream";

            if (fileStream.CanSeek)
                fileStream.Position = 0;
            try
            {
                await EnsureBucketExists();

                var upload = new PutObjectArgs()
                    .WithBucket(BucketName)
                    .WithObject(fileName)
                    .WithStreamData(fileStream)
                    .WithObjectSize(fileStream.Length)
                    .WithContentType(contentType);
                await _minioClient.PutObjectAsync(upload);
                return true;
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                return false;
            }
        }

        private async Task<MemoryStream?> DownloadFileFromStorage(string fileName)
        {
            var memoryStream = new MemoryStream();
            try
            {
                var getObjectArgs = new GetObjectArgs()
                    .WithBucket(BucketName)
                    .WithObject(fileName)
                    .WithCallbackStream(stream =>
                    {
                        stream.CopyTo(memoryStream);
                        memoryStream.Seek(0, SeekOrigin.Begin);
                    });
                await _minioClient.GetObjectAsync(getObjectArgs);

                return memoryStream;
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }

            return null;
        }

        public async Task<bool> DeleteFileFromStorage(string fileName)
        {
            try
            {
                var args = new RemoveObjectArgs()
                    .WithBucket(BucketName)
                    .WithObject(fileName);
                await _minioClient.RemoveObjectAsync(args);
                return true;
            }
            catch (MinioException)
            {
                return false;
            }
        }
    }
}
