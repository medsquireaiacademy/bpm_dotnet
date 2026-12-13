using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using ImageMagick;
using Microsoft.AspNetCore.Mvc;
using beeproperties.admin.webapi.models.DTO.Helper;
using beeproperties.admin.webapi.models.DTO.Response;

namespace beeproperties.admin.webapi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UploadController : ControllerBase
    {
        private readonly IWebHostEnvironment _environment;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<UploadController> _logger;

        public UploadController(
            IWebHostEnvironment environment,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ILogger<UploadController> logger)
        {
            _environment = environment;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        private const string DefaultImgBbEndpoint = "https://api.imgbb.com/1/upload";

        private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp", ".heic", ".heif", ".bmp", ".gif", ".tiff", ".tif"
        };

        private static readonly HashSet<string> DocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".doc", ".docx", ".csv", ".txt"
        };

        private const long MaxFileSizeBytes = 25 * 1024 * 1024; // 25 MB raw input
        private const uint MaxImageDimension = 1920;
        private const uint WebpQuality = 82;
        private const long AlreadyOptimizedWebpBytes = 512 * 1024;

        [HttpPost]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(SuccessResponse<FileUploadResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UploadFile(IFormFile? file, CancellationToken cancellationToken = default)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new SuccessResponse("No file was uploaded.", StatusCodes.Status400BadRequest) { Success = false });
            }

            if (file.Length > MaxFileSizeBytes)
            {
                return BadRequest(new SuccessResponse("File exceeds the maximum allowed size of 25 MB.", StatusCodes.Status400BadRequest) { Success = false });
            }

            var ext = Path.GetExtension(file.FileName);
            var isImage = !string.IsNullOrWhiteSpace(ext) && ImageExtensions.Contains(ext);
            var isDoc = !string.IsNullOrWhiteSpace(ext) && DocumentExtensions.Contains(ext);

            if (!isImage && !isDoc)
            {
                return BadRequest(new SuccessResponse($"File type '{ext}' is not supported.", StatusCodes.Status400BadRequest) { Success = false });
            }

            var webRoot = _environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadsDir = Path.Combine(webRoot, "uploads");
            if (!Directory.Exists(uploadsDir))
            {
                Directory.CreateDirectory(uploadsDir);
            }

            if (isImage)
            {
                using var inputStream = new MemoryStream();
                await file.CopyToAsync(inputStream, cancellationToken);
                var rawBytes = inputStream.ToArray();

                byte[] outputBytes;
                try
                {
                    using var image = new MagickImage(rawBytes);
                    if (image.Width == 0 || image.Height == 0)
                    {
                        return BadRequest(new SuccessResponse("Uploaded image has invalid dimensions or is corrupted.", StatusCodes.Status400BadRequest) { Success = false });
                    }

                    var isAlreadyCompactWebp =
                        ext.Equals(".webp", StringComparison.OrdinalIgnoreCase) &&
                        rawBytes.LongLength <= AlreadyOptimizedWebpBytes &&
                        image.Width <= MaxImageDimension &&
                        image.Height <= MaxImageDimension;

                    if (isAlreadyCompactWebp)
                    {
                        outputBytes = rawBytes;
                    }
                    else
                    {
                        image.AutoOrient();
                        if (image.Width > MaxImageDimension || image.Height > MaxImageDimension)
                        {
                            image.Resize(new MagickGeometry(MaxImageDimension, MaxImageDimension)
                            {
                                IgnoreAspectRatio = false,
                                Greater = true
                            });
                        }
                        image.Strip();
                        image.Format = MagickFormat.WebP;
                        image.Quality = WebpQuality;
                        outputBytes = image.ToByteArray();
                    }
                }
                catch (MagickException)
                {
                    return BadRequest(new SuccessResponse(
                        "Invalid or corrupted image file. Supported formats: JPG, JPEG, PNG, WEBP, HEIC, HEIF, BMP, GIF, TIFF.",
                        StatusCodes.Status400BadRequest) { Success = false });
                }

                var contentHash = Convert.ToHexString(SHA256.HashData(outputBytes)).ToLowerInvariant();
                var webpFileName = $"{contentHash}.webp";
                var baseName = Path.GetFileNameWithoutExtension(file.FileName);
                var cleanFileName = string.IsNullOrWhiteSpace(baseName) ? webpFileName : $"{baseName}.webp";

                var imgbbApiKey = (
                    Environment.GetEnvironmentVariable("IMGBB_API_KEY")
                    ?? _configuration["IMGBB_API_KEY"]
                    ?? string.Empty
                ).Trim();

                if (string.IsNullOrWhiteSpace(imgbbApiKey))
                {
                    _logger.LogWarning("ImgBB image upload attempted while IMGBB_API_KEY is not configured.");
                    return StatusCode(StatusCodes.Status503ServiceUnavailable, new SuccessResponse(
                        "Image hosting service is not configured. Set IMGBB_API_KEY in backend .env.",
                        StatusCodes.Status503ServiceUnavailable) { Success = false });
                }

                var imgbbEndpoint = (
                    Environment.GetEnvironmentVariable("IMGBB_API_URL")
                    ?? _configuration["IMGBB_API_URL"]
                    ?? DefaultImgBbEndpoint
                ).Trim();

                try
                {
                    var httpClient = _httpClientFactory.CreateClient();
                    httpClient.Timeout = TimeSpan.FromSeconds(45);

                    using var formContent = new MultipartFormDataContent();
                    formContent.Add(new StringContent(imgbbApiKey), "key");

                    var imageContent = new ByteArrayContent(outputBytes);
                    imageContent.Headers.ContentType = new MediaTypeHeaderValue("image/webp");
                    formContent.Add(imageContent, "image", webpFileName);

                    using var imgbbResponse = await httpClient.PostAsync(imgbbEndpoint, formContent, cancellationToken);
                    var responseBody = await imgbbResponse.Content.ReadAsStringAsync(cancellationToken);

                    if (!imgbbResponse.IsSuccessStatusCode)
                    {
                        _logger.LogWarning("ImgBB upload failed with status code {StatusCode}.", (int)imgbbResponse.StatusCode);
                        return StatusCode(StatusCodes.Status502BadGateway, new SuccessResponse(
                            "Image hosting upload failed. Please try again.",
                            StatusCodes.Status502BadGateway) { Success = false });
                    }

                    using var doc = JsonDocument.Parse(responseBody);
                    var root = doc.RootElement;
                    var isSuccess = root.TryGetProperty("success", out var successProp) && successProp.ValueKind == JsonValueKind.True;
                    string? hostedUrl = null;
                    if (root.TryGetProperty("data", out var dataProp) && dataProp.ValueKind == JsonValueKind.Object)
                    {
                        if (dataProp.TryGetProperty("url", out var urlProp) && urlProp.ValueKind == JsonValueKind.String)
                        {
                            hostedUrl = urlProp.GetString();
                        }
                        else if (dataProp.TryGetProperty("display_url", out var displayProp) && displayProp.ValueKind == JsonValueKind.String)
                        {
                            hostedUrl = displayProp.GetString();
                        }
                    }

                    if (!isSuccess || string.IsNullOrWhiteSpace(hostedUrl))
                    {
                        _logger.LogWarning("ImgBB upload response did not return a hosted image URL.");
                        return StatusCode(StatusCodes.Status502BadGateway, new SuccessResponse(
                            "Image hosting service returned an invalid response.",
                            StatusCodes.Status502BadGateway) { Success = false });
                    }

                    return Ok(new SuccessResponse<FileUploadResponseDto>(new FileUploadResponseDto
                    {
                        Url = hostedUrl,
                        FileName = cleanFileName,
                        FileType = "image/webp",
                        FileSizeBytes = outputBytes.LongLength,
                        FileSizeFormatted = FormatFileSize(outputBytes.LongLength)
                    }, "Image converted to WEBP and uploaded successfully."));
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    _logger.LogWarning("ImgBB upload timed out.");
                    return StatusCode(StatusCodes.Status504GatewayTimeout, new SuccessResponse(
                        "Image upload timed out while contacting the image hosting service.",
                        StatusCodes.Status504GatewayTimeout) { Success = false });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "ImgBB upload encountered a network or serialization error.");
                    return StatusCode(StatusCodes.Status502BadGateway, new SuccessResponse(
                        "Unable to reach the image hosting service. Please try again.",
                        StatusCodes.Status502BadGateway) { Success = false });
                }
            }

            // Document upload preserved as-is
            var uniqueDocName = $"{Guid.NewGuid():N}{ext}";
            var docPath = Path.Combine(uploadsDir, uniqueDocName);

            using (var stream = new FileStream(docPath, FileMode.Create))
            {
                await file.CopyToAsync(stream, cancellationToken);
            }

            var docResult = new FileUploadResponseDto
            {
                Url = $"/uploads/{uniqueDocName}",
                FileName = file.FileName,
                FileType = file.ContentType,
                FileSizeBytes = file.Length,
                FileSizeFormatted = FormatFileSize(file.Length)
            };

            return Ok(new SuccessResponse<FileUploadResponseDto>(docResult, "File uploaded successfully."));
        }

        private static string FormatFileSize(long bytes)
        {
            return bytes > 1024 * 1024
                ? $"{bytes / (1024.0 * 1024.0):F1} MB"
                : $"{bytes / 1024.0:F1} KB";
        }
    }
}
