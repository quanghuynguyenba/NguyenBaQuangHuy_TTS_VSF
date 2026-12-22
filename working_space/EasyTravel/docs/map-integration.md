> **Ghi chú:** Đã hiện thực trong `MAP-01` theo Clean Architecture (`backend/src/Modules/KB/KB/`); code mẫu bên dưới chỉ tham khảo — xem `.agent-workspace/features/MAP-01-goong-maps/SPEC.md` và `PROJECT-PROFILE.md` §10.

# Hướng Dẫn Tích Hợp Bản Đồ Tối Ưu Chi Phí & High Availability (.NET Backend)

Tài liệu này hướng dẫn tích hợp bản đồ cho website tại Việt Nam (đầy đủ 4 tính năng: **Map + Marker**, **Autocomplete**, **Geocoding**, **Routing**) với kiến trúc **0 VNĐ chi phí nền**, tối ưu hóa lưu đệm trên **.NET** và **tự động chuyển đổi dự phòng (Auto-Fallback)** sang OpenStreetMap khi Goong Maps hết quota hoặc gián đoạn.

---

## 1. Kiến Trúc Tổng Quan & Luồng Xử Lý Fallback

Hệ thống tách biệt lớp hiển thị và lớp xử lý dữ liệu thông minh qua Backend .NET để đảm bảo **không bao giờ chết tính năng** và **tận dụng tối đa gói miễn phí**:

```text

+-----------------------------------------------------------------------+

|                           FRONTEND (Browser)                          |

|  [ MapLibre GL JS ] ---> Tải bản đồ nền & vẽ Marker (0 VNĐ vĩnh viễn) |

|         |                                                             |

|         v (Debounce 500ms, tối thiểu 3 ký tự, kèm sessiontoken)       |

+---------|-------------------------------------------------------------+

          | HTTP Request (Không chứa API Key)

          v

+-----------------------------------------------------------------------+

|                     [ASP.NET](http://ASP.NET) CORE BACKEND PROXY                        |

|  Bước 1: Kiểm tra IMemoryCache / Redis                                |

|     ├── Trúng Cache (Hit) ──> Trả về ngay (0 request ra ngoài)        |

|     └── Trượt Cache (Miss) ──> Chuyển sang Bước 2                     |

|                                                                       |

|  Bước 2: Gọi Primary Provider (Goong Maps API)                        |

|     ├── Thành công (200 OK) ──> Lưu Cache & Trả về Frontend           |

|     └── Lỗi / Hết Quota (402, 403, 429, 5xx, Timeout) ──> Bước 3      |

|                                                                       |

|  Bước 3: Auto-Fallback sang OpenStreetMap (Miễn phí không giới hạn)   |

|     ├── Tìm kiếm / Geocode ──> Gọi Nominatim API                      |

|     └── Vẽ đường đi        ──> Gọi OSRM Public API                    |

|     └── Chuẩn hóa JSON về cùng format Goong ──> Lưu Cache ngắn hạn    |

+-----------------------------------------------------------------------+

**2. Cấu Hình Dự Án .NET (**`appsettings.json`**)**

Không hardcode API Key trong code. Khai báo cấu hình trong `appsettings.json` hoặc User Secrets / Environment Variables:

**json**

```
{
  "MapSettings": {
    "GoongApiKey": "YOUR_GOONG_REST_API_KEY",
    "GoongBaseUrl": "https://goong.io",
    "NominatimBaseUrl": "https://openstreetmap.org",
    "OsrmBaseUrl": "https://project-osrm.org",
    "TimeoutSeconds": 5,
    "UserAgent": "YourAppName/1.0 (contact@yourdomain.com)"
  }
}

```

Hãy thận trọng khi sử dụng mã.

> **Lưu ý quan trọng về Nominatim:** Chính sách sử dụng của OpenStreetMap Nominatim **bắt buộc** mọi request phải đính kèm header `User-Agent` hợp lệ (tên ứng dụng + email liên hệ), nếu không sẽ bị chặn ngay lập tức (HTTP 403).

---

**3. Triển Khai Code Backend (.NET 8 Minimal API / Controller)**

**3.1. Đăng ký Services trong** `Program.cs`

**csharp**

```
using Microsoft.Extensions.Caching.Memory;

var builder = WebApplication.CreateBuilder(args);

// 1. Đăng ký MemoryCache
builder.Services.AddMemoryCache();

// 2. Đăng ký HttpClient với Timeout ngắn (5s) để kích hoạt Fallback nhanh nếu Goong chậm
builder.Services.AddHttpClient("MapClient", client =>
{
    var timeout = builder.Configuration.GetValue<int>("MapSettings:TimeoutSeconds", 5);
    client.Timeout = TimeSpan.FromSeconds(timeout);
});

builder.Services.AddScoped<IMapProxyService, MapProxyService>();
builder.Services.AddControllers();

var app = builder.Build();
app.MapControllers();
app.Run();

```

Hãy thận trọng khi sử dụng mã.

**3.2. Service Xử Lý Cache & Auto-Fallback (**`MapProxyService.cs`**)**

Service này thực hiện gọi Goong Maps trước; nếu Goong trả về lỗi HTTP (hết tiền, quá rate-limit, sập server) hoặc gặp Exception (timeout), hệ thống tự động gọi sang Nominatim/OSRM và **chuẩn hóa dữ liệu đầu ra giống hệt cấu trúc JSON của Goong** để Frontend không cần sửa code.

**csharp**

```
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Caching.Memory;

public interface IMapProxyService
{
    Task<string> AutoCompleteAsync(string input, string? sessionToken);
    Task<string> PlaceDetailAsync(string placeId, string? sessionToken);
    Task<string> GeocodeAsync(string address);
    Task<string> ReverseGeocodeAsync(double lat, double lng);
    Task<string> GetDirectionAsync(string origin, string destination, string vehicle);
}

public class MapProxyService : IMapProxyService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _cache;
    private readonly IConfiguration _config;
    private readonly ILogger<MapProxyService> _logger;

    private string GoongKey => _config["MapSettings:GoongApiKey"] ?? "";
    private string GoongUrl => _config["MapSettings:GoongBaseUrl"] ?? "https://goong.io";
    private string NominatimUrl => _config["MapSettings:NominatimBaseUrl"] ?? "https://openstreetmap.org";
    private string OsrmUrl => _config["MapSettings:OsrmBaseUrl"] ?? "https://project-osrm.org";
    private string UserAgent => _config["MapSettings:UserAgent"] ?? "VietnamMapApp/1.0";

    public MapProxyService(
        IHttpClientFactory httpClientFactory,
        IMemoryCache cache,
        IConfiguration config,
        ILogger<MapProxyService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _cache = cache;
        _config = config;
        _logger = logger;
    }

    // 1. AUTOCOMPLETE (Tìm kiếm gợi ý địa chỉ)
    public async Task<string> AutoCompleteAsync(string input, string? sessionToken)
    {
        var normalized = input.Trim().ToLowerInvariant();
        if (normalized.Length < 3) return "{\"predictions\":[]}";

        var cacheKey = \$"ac:{normalized}";
        if (_cache.TryGetValue(cacheKey, out string? cached) && cached != null)
            return cached;

        // Thử gọi Goong Maps
        var url = \$"{GoongUrl}/Place/AutoComplete?api_key={GoongKey}&input={Uri.EscapeDataString(normalized)}&sessiontoken={sessionToken}";
        var goongResult = await TryCallGoongAsync(url);

        if (goongResult != null)
        {
            _cache.Set(cacheKey, goongResult, TimeSpan.FromDays(7));
            return goongResult;
        }

        // Fallback sang OSM Nominatim
        _logger.LogWarning("Goong AutoComplete failed. Falling back to Nominatim for query: {Query}", normalized);
        var fallbackResult = await FallbackNominatimSearchAsync(normalized);
        
        // Cache ngắn hạn (1 giờ) cho dữ liệu fallback để sớm quay lại dùng Goong khi có quota
        _cache.Set(cacheKey, fallbackResult, TimeSpan.FromHours(1));
        return fallbackResult;
    }

    // 2. PLACE DETAIL (Lấy tọa độ từ place_id)
    public async Task<string> PlaceDetailAsync(string placeId, string? sessionToken)
    {
        var cacheKey = \$"pd:{placeId}";
        if (_cache.TryGetValue(cacheKey, out string? cached) && cached != null)
            return cached;

        // Nếu placeId sinh ra từ Fallback OSM (có tiền tố "osm_")
        if (placeId.StartsWith("osm_"))
        {
            // Tọa độ đã được nhúng sẵn trong place_id giả lập: osm_{lat}_{lng}
            var parts = placeId.Split('_');
            if (parts.Length == 3)
            {
                var osmDetail = new
                {
                    result = new
                    {
                        geometry = new
                        {
                            location = new { lat = double.Parse(parts[1]), lng = double.Parse(parts[2]) }
                        }
                    },
                    provider = "osm_fallback"
                };
                return JsonSerializer.Serialize(osmDetail);
            }
        }

        var url = \$"{GoongUrl}/Place/Detail?api_key={GoongKey}&place_id={Uri.EscapeDataString(placeId)}&sessiontoken={sessionToken}";
        var goongResult = await TryCallGoongAsync(url);

        if (goongResult != null)
        {
            _cache.Set(cacheKey, goongResult, TimeSpan.FromDays(30));
            return goongResult;
        }

        return "{\"error\":\"Place detail unavailable\"}";
    }

    // 3. GEOCODING (Địa chỉ -> Tọa độ)
    public async Task<string> GeocodeAsync(string address)
    {
        var normalized = address.Trim().ToLowerInvariant();
        var cacheKey = \$"geo:{normalized}";
        if (_cache.TryGetValue(cacheKey, out string? cached) && cached != null)
            return cached;

        var url = \$"{GoongUrl}/geocode?address={Uri.EscapeDataString(normalized)}&api_key={GoongKey}";
        var goongResult = await TryCallGoongAsync(url);

        if (goongResult != null)
        {
            _cache.Set(cacheKey, goongResult, TimeSpan.FromDays(30));
            return goongResult;
        }

        _logger.LogWarning("Goong Geocode failed. Falling back to Nominatim for: {Address}", normalized);
        var fallbackResult = await FallbackNominatimGeocodeAsync(normalized);
        _cache.Set(cacheKey, fallbackResult, TimeSpan.FromHours(1));
        return fallbackResult;
    }

    // 4. REVERSE GEOCODING (Tọa độ -> Địa chỉ)
    public async Task<string> ReverseGeocodeAsync(double lat, double lng)
    {
        // Làm tròn 5 chữ số thập phân (~1.1m) để tối ưu tỷ lệ trúng Cache
        var latRound = Math.Round(lat, 5);
        var lngRound = Math.Round(lng, 5);
        var cacheKey = \$"rgeo:{latRound}_{lngRound}";

        if (_cache.TryGetValue(cacheKey, out string? cached) && cached != null)
            return cached;

        var url = \$"{GoongUrl}/Geocode?latlng={latRound},{lngRound}&api_key={GoongKey}";
        var goongResult = await TryCallGoongAsync(url);

        if (goongResult != null)
        {
            _cache.Set(cacheKey, goongResult, TimeSpan.FromDays(30));
            return goongResult;
        }

        _logger.LogWarning("Goong ReverseGeocode failed. Falling back to Nominatim.");
        var client = _httpClientFactory.CreateClient("MapClient");
        client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);

        var osmUrl = \$"{NominatimUrl}/reverse?format=json&lat={latRound}&lon={lngRound}&accept-language=vi";
        var res = await client.GetStringAsync(osmUrl);
        using var doc = JsonDocument.Parse(res);
        var displayName = doc.RootElement.TryGetProperty("display_name", out var dn) ? dn.GetString() : "Không xác định";

        var normalizedResponse = JsonSerializer.Serialize(new
        {
            results = new[] { new { formatted_address = displayName } },
            provider = "osm_fallback"
        });

        _cache.Set(cacheKey, normalizedResponse, TimeSpan.FromHours(1));
        return normalizedResponse;
    }

    // 5. ROUTING / DIRECTION (Vẽ đường đi giữa 2 điểm)
    public async Task<string> GetDirectionAsync(string origin, string destination, string vehicle)
    {
        var cacheKey = \$"dir:{origin}_{destination}_{vehicle}";
        if (_cache.TryGetValue(cacheKey, out string? cached) && cached != null)
            return cached;

        var url = \$"{GoongUrl}/Direction?origin={origin}&destination={destination}&vehicle={vehicle}&api_key={GoongKey}";
        var goongResult = await TryCallGoongAsync(url);

        if (goongResult != null)
        {
            _cache.Set(cacheKey, goongResult, TimeSpan.FromHours(24));
            return goongResult;
        }

        // Fallback sang OSRM Public Server
        _logger.LogWarning("Goong Direction failed. Falling back to OSRM.");
        var fallbackRoute = await FallbackOsrmDirectionAsync(origin, destination, vehicle);
        _cache.Set(cacheKey, fallbackRoute, TimeSpan.FromHours(1));
        return fallbackRoute;
    }

    // =========================================================================
    // HELPER: GỌI GOONG & KIỂM TRA LỖI QUOTA / RATE LIMIT
    // =========================================================================
    private async Task<string?> TryCallGoongAsync(string url)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(GoongKey)) return null;

            var client = _httpClientFactory.CreateClient("MapClient");
            var response = await client.GetAsync(url);

            // Nếu hết tiền (402), bị khóa key (403), quá giới hạn request/phút (429) hoặc lỗi server (5xx)
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Goong API returned HTTP {StatusCode}", (int)response.StatusCode);
                return null;
            }

            var content = await response.Content.ReadAsStringAsync();
            
            // Kiểm tra thêm trường hợp Goong trả HTTP 200 nhưng body báo lỗi quota
            if (content.Contains("\"error\"") && content.Contains("limit", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return content;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception when calling Goong API");
            return null;
        }
    }

    // =========================================================================
    // ADAPTERS: CHUẨN HÓA DỮ LIỆU OSM VỀ ĐÚNG FORMAT CỦA GOONG MAPS
    // =========================================================================
    private async Task<string> FallbackNominatimSearchAsync(string query)
    {
        var client = _httpClientFactory.CreateClient("MapClient");
        client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);

        // Giới hạn tìm kiếm trong lãnh thổ Việt Nam (countrycodes=vn)
        var url = \$"{NominatimUrl}/search?format=json&q={Uri.EscapeDataString(query)}&countrycodes=vn&limit=5&accept-language=vi";
        var rawJson = await client.GetStringAsync(url);
        using var doc = JsonDocument.Parse(rawJson);

        var predictions = new List<object>();
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            var desc = item.GetProperty("display_name").GetString();
            var lat = item.GetProperty("lat").GetString();
            var lon = item.GetProperty("lon").GetString();

            predictions.Add(new
            {
                description = desc,
                place_id = \$"osm_{lat}_{lon}" // Đóng gói sẵn tọa độ để PlaceDetail lấy ngay không cần gọi thêm API
            });
        }

        return JsonSerializer.Serialize(new { predictions, provider = "osm_fallback" });
    }

    private async Task<string> FallbackNominatimGeocodeAsync(string address)
    {
        var client = _httpClientFactory.CreateClient("MapClient");
        client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);

        var url = \$"{NominatimUrl}/search?format=json&q={Uri.EscapeDataString(address)}&countrycodes=vn&limit=1&accept-language=vi";
        var rawJson = await client.GetStringAsync(url);
        using var doc = JsonDocument.Parse(rawJson);

        var results = new List<object>();
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            results.Add(new
            {
                formatted_address = item.GetProperty("display_name").GetString(),
                geometry = new
                {
                    location = new
                    {
                        lat = double.Parse(item.GetProperty("lat").GetString()!),
                        lng = double.Parse(item.GetProperty("lon").GetString()!)
                    }
                }
            });
        }

        return JsonSerializer.Serialize(new { results, provider = "osm_fallback" });
    }

    private async Task<string> FallbackOsrmDirectionAsync(string origin, string destination, string vehicle)
    {
        // Lưu ý: Goong truyền "lat,lng" nhưng OSRM yêu cầu "lng,lat"
        var oParts = origin.Split(',');
        var dParts = destination.Split(',');
        var osrmCoords = \$"{oParts[1].Trim()},{oParts[0].Trim()};{dParts[1].Trim()},{dParts[0].Trim()}";

        var profile = vehicle == "bike" ? "bike" : "driving";
        var url = \$"{OsrmUrl}/route/v1/{profile}/{osrmCoords}?overview=full&geometries=polyline";

        var client = _httpClientFactory.CreateClient("MapClient");
        var rawJson = await client.GetStringAsync(url);
        using var doc = JsonDocument.Parse(rawJson);

        var routes = new List<object>();
        if (doc.RootElement.TryGetProperty("routes", out var osrmRoutes) && osrmRoutes.GetArrayLength() > 0)
        {
            var firstRoute = osrmRoutes[0];
            var geometry = firstRoute.GetProperty("geometry").GetString();
            var distance = firstRoute.GetProperty("distance").GetDouble(); // mét
            var duration = firstRoute.GetProperty("duration").GetDouble(); // giây

            routes.Add(new
            {
                overview_polyline = new { points = geometry },
                legs = new[]
                {
                    new
                    {
                        distance = new { value = (int)distance, text = \$"{Math.Round(distance / 1000, 1)} km" },
                        duration = new { value = (int)duration, text = \$"{Math.Round(duration / 60)} phút" }
                    }
                }
            });
        }

        return JsonSerializer.Serialize(new { routes, provider = "osrm_fallback" });
    }
}

```

Hãy thận trọng khi sử dụng mã.

**3.3. Controller Tiếp Nhận Request (**`MapController.cs`**)**

**csharp**

```
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/map")]
public class MapController : ControllerBase
{
    private readonly IMapProxyService _mapService;

    public MapController(IMapProxyService mapService)
    {
        _mapService = mapService;
    }

    [HttpGet("autocomplete")]
    public async Task<IActionResult> AutoComplete([FromQuery] string input, [FromQuery] string? sessiontoken)
    {
        if (string.IsNullOrWhiteSpace(input)) return Ok(new { predictions = Array.Empty<object>() });
        var json = await _mapService.AutoCompleteAsync(input, sessiontoken);
        return Content(json, "application/json");
    }

    [HttpGet("place-detail")]
    public async Task<IActionResult> PlaceDetail([FromQuery] string place_id, [FromQuery] string? sessiontoken)
    {
        if (string.IsNullOrWhiteSpace(place_id)) return BadRequest("Missing place_id");
        var json = await _mapService.PlaceDetailAsync(place_id, sessiontoken);
        return Content(json, "application/json");
    }

    [HttpGet("geocode")]
    public async Task<IActionResult> Geocode([FromQuery] string address)
    {
        if (string.IsNullOrWhiteSpace(address)) return BadRequest("Missing address");
        var json = await _mapService.GeocodeAsync(address);
        return Content(json, "application/json");
    }

    [HttpGet("reverse-geocode")]
    public async Task<IActionResult> ReverseGeocode([FromQuery] double lat, [FromQuery] double lng)
    {
        var json = await _mapService.ReverseGeocodeAsync(lat, lng);
        return Content(json, "application/json");
    }

    [HttpGet("direction")]
    public async Task<IActionResult> Direction(
        [FromQuery] string origin,
        [FromQuery] string destination,
        [FromQuery] string vehicle = "car")
    {
        if (string.IsNullOrWhiteSpace(origin) || string.IsNullOrWhiteSpace(destination))
            return BadRequest("Missing origin or destination");

        var json = await _mapService.GetDirectionAsync(origin, destination, vehicle);
        return Content(json, "application/json");
    }
}

```

Hãy thận trọng khi sử dụng mã.

---

**4. Điểm Nổi Bật Của Giải Pháp Này**

1. **Zero Breaking Change cho Frontend:** Nhờ lớp Adapter trong `MapProxyService.cs`, dù dữ liệu trả về từ Goong hay từ OSM (Nominatim/OSRM), cấu trúc JSON (`predictions`, `place_id`, `overview_polyline.points`, `legs[0].distance`) đều đồng nhất 100%. Frontend với **MapLibre GL JS** hoạt động trơn tru mà không cần viết nhánh xử lý riêng cho từng nhà cung cấp.
2. **Tiết kiệm thêm 1 bước gọi API khi Fallback:** Khi Goong lỗi ở bước Autocomplete, hàm `FallbackNominatimSearchAsync` đóng gói luôn tọa độ vào `place_id` dạng `osm_{lat}_{lon}`. Khi người dùng chọn địa chỉ, `PlaceDetailAsync` bóc tách trực tiếp tọa độ từ chuỗi này mà không cần gọi thêm request thứ 2 ra Internet.
3. **Tự động phục hồi (Self-Healing):** Dữ liệu khi chạy Fallback chỉ được lưu cache trong **1 giờ** (`TimeSpan.FromHours(1)`), trong khi dữ liệu từ Goong được lưu từ **24 giờ đến 30 ngày**. Ngay khi tài khoản Goong của bạn được nạp thêm tiền hoặc reset giới hạn theo phút, hệ thống sẽ tự động quay lại ưu tiên dữ liệu chi tiết ngõ hẻm của Goong.
4. **Hạn chế Rate-Limit của OSM:** Nhờ lớp `IMemoryCache` nằm ở tầng ngoài cùng, ngay cả khi rơi vào trạng thái Fallback sang Nominatim (vốn giới hạn 1 request/giây), các truy vấn trùng lặp từ nhiều người dùng vẫn được phục vụ tức thì từ RAM của server .NET.

---

**5. Checklist Triển Khai**

- [ ] Thêm `GoongApiKey` và `UserAgent` (kèm email thật của dự án) vào `appsettings.json`.
- [ ] Bật Rate Limiting trên [ASP.NET](http://ASP.NET) Core (`AddRateLimiter`) cho các endpoint `/api/map/*` (ví dụ: tối đa 30 request/phút mỗi IP người dùng) để chống bot spam làm cạn quota Goong.
- [ ] Sử dụng **MapLibre GL JS** kết hợp style miễn phí từ OpenFreeMap trên Frontend để không tốn lượt *Map Loads*.
- [ ] Kiểm thử tính năng Fallback bằng cách điền thử một chuỗi `GoongApiKey` sai trong môi trường Dev và kiểm tra trường `"provider": "osm_fallback"` trong JSON trả về.

Để giải quyết triệt để vấn đề độ trễ (latency) khi Goong hết quota hoặc gặp sự cố, mình khuyên bạn nên dùng **cơ chế Circuit Breaker kết hợp trực tiếp với** `IMemoryCache`.

Cách này không cần cài thêm thư viện ngoài (như `Polly`), giúp bạn **tùy biến thời gian ngắt mạch linh hoạt theo từng loại lỗi** (ví dụ: hết tiền HTTP 402/403 thì ngắt 30–60 phút, còn lỗi quá tải HTTP 429 hoặc timeout thì chỉ ngắt ngắn 1–2 phút).

Dưới đây là phần cập nhật chi tiết cho `MapProxyService.cs` và tài liệu hệ thống:

---

**1. Luồng hoạt động của Smart Circuit Breaker**

- **Trạng thái Closed (Bình thường):** Mọi request chưa trúng cache đều gọi ưu tiên qua Goong Maps.
- **Kích hoạt ngắt mạch (Trip Circuit):**
  - Nếu Goong trả về **HTTP 402 (Hết tiền)** hoặc **HTTP 403 (Sai/Khóa Key)**: Lưu cờ ngắt mạch vào `IMemoryCache` trong **30 phút**.
  - Nếu Goong trả về **HTTP 429 (Quá giới hạn request/phút)** hoặc **Lỗi mạng / Timeout (5s)**: Lưu cờ ngắt mạch trong **1 phút** (để chờ Goong reset giới hạn phút).
- **Trạng thái Open (Đang ngắt mạch):** Trong suốt thời gian cờ còn hiệu lực, hệ thống **bỏ qua bước gọi Goong (0ms độ trễ)** và chuyển thẳng sang Nominatim / OSRM.
- **Trạng thái Half-Open (Tự phục hồi):** Khi cờ hết hạn trong Cache, request tiếp theo sẽ tự động thử gọi lại Goong. Nếu thành công, mạch đóng lại bình thường; nếu vẫn lỗi, mạch tiếp tục mở thêm một chu kỳ nữa.

---

**2. Code cập nhật cho** `MapProxyService.cs` **(.NET 8)**

Bạn chỉ cần cập nhật phần hằng số khóa Circuit Breaker và hàm `TryCallGoongAsync` trong `MapProxyService.cs`:

**csharp**

```
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

public class MapProxyService : IMapProxyService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _cache;
    private readonly IConfiguration _config;
    private readonly ILogger<MapProxyService> _logger;

    // Khóa lưu trạng thái Circuit Breaker trong IMemoryCache
    private const string CIRCUIT_BREAKER_KEY = "goong_circuit_breaker_open";

    private string GoongKey => _config["MapSettings:GoongApiKey"] ?? "";
    private string GoongUrl => _config["MapSettings:GoongBaseUrl"] ?? "https://goong.io";
    private string NominatimUrl => _config["MapSettings:NominatimBaseUrl"] ?? "https://openstreetmap.org";
    private string OsrmUrl => _config["MapSettings:OsrmBaseUrl"] ?? "https://project-osrm.org";
    private string UserAgent => _config["MapSettings:UserAgent"] ?? "VietnamMapApp/1.0";

    public MapProxyService(
        IHttpClientFactory httpClientFactory,
        IMemoryCache cache,
        IConfiguration config,
        ILogger<MapProxyService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _cache = cache;
        _config = config;
        _logger = logger;
    }

    // ... (Giữ nguyên các hàm AutoCompleteAsync, PlaceDetailAsync, GeocodeAsync, ReverseGeocodeAsync, GetDirectionAsync) ...

    // =========================================================================
    // HELPER: GỌI GOONG KÈM SMART CIRCUIT BREAKER (IMemoryCache)
    // =========================================================================
    private async Task<string?> TryCallGoongAsync(string url)
    {
        // 1. Kiểm tra xem API Key có trống không
        if (string.IsNullOrWhiteSpace(GoongKey)) return null;

        // 2. KIỂM TRA TRẠNG THÁI CIRCUIT BREAKER (Trạng thái OPEN)
        // Nếu đang ngắt mạch -> Bỏ qua Goong ngay lập tức (0ms độ trễ), chuyển thẳng sang Fallback
        if (_cache.TryGetValue(CIRCUIT_BREAKER_KEY, out string? openReason))
        {
            _logger.LogInformation("Circuit Breaker is OPEN ({Reason}). Bypassing Goong API.", openReason);
            return null;
        }

        try
        {
            var client = _httpClientFactory.CreateClient("MapClient");
            var response = await client.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                HandleGoongFailure(response.StatusCode);
                return null;
            }

            var content = await response.Content.ReadAsStringAsync();

            // Kiểm tra trường hợp Goong trả HTTP 200 nhưng body chứa thông báo hết hạn mức
            if (content.Contains("\"error\"") && content.Contains("limit", StringComparison.OrdinalIgnoreCase))
            {
                TripCircuitBreaker(TimeSpan.FromMinutes(30), "Quota limit exceeded in response body");
                return null;
            }

            return content;
        }
        catch (TaskCanceledException) // Hết thời gian Timeout (5s)
        {
            TripCircuitBreaker(TimeSpan.FromMinutes(2), "Goong API Timeout");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected exception when calling Goong API");
            TripCircuitBreaker(TimeSpan.FromMinutes(1), "Network/Server Exception");
            return null;
        }
    }

    // Phân loại lỗi để quyết định thời gian ngắt mạch phù hợp
    private void HandleGoongFailure(HttpStatusCode statusCode)
    {
        switch (statusCode)
        {
            case HttpStatusCode.PaymentRequired: // 402: Hết tiền / Hết Credit
            case HttpStatusCode.Forbidden:       // 403: Key bị khóa hoặc sai quyền
            case HttpStatusCode.Unauthorized:    // 401: Key không hợp lệ
                TripCircuitBreaker(TimeSpan.FromMinutes(30), $"HTTP {(int)statusCode} - Billing/Auth Error");
                break;

            case HttpStatusCode.TooManyRequests: // 429: Vượt giới hạn request/phút
                TripCircuitBreaker(TimeSpan.FromMinutes(1), "HTTP 429 - Rate Limit Exceeded");
                break;

            default:                             // 500, 502, 503, 504: Lỗi phía server Goong
                TripCircuitBreaker(TimeSpan.FromMinutes(3), $"HTTP {(int)statusCode} - Goong Server Error");
                break;
        }
    }

    // Kích hoạt ngắt mạch bằng cách lưu cờ vào IMemoryCache
    private void TripCircuitBreaker(TimeSpan breakDuration, string reason)
    {
        // Chỉ ghi log cảnh báo tại thời điểm mạch bắt đầu chuyển từ Closed sang Open
        if (!_cache.TryGetValue(CIRCUIT_BREAKER_KEY, out _))
        {
            _logger.LogWarning(
                "Tripping Goong Circuit Breaker for {Minutes} minutes. Reason: {Reason}",
                breakDuration.TotalMinutes,
                reason);
        }

        _cache.Set(CIRCUIT_BREAKER_KEY, reason, breakDuration);
    }

    // ... (Giữ nguyên các hàm Adapter FallbackNominatim... và FallbackOsrmDirectionAsync) ...
}

```

Hãy thận trọng khi sử dụng mã.

---

**3. Thêm Endpoint Kiểm Tra Trạng Thái Sức Khỏe (Health Check)**

Bạn có thể thêm một endpoint nhỏ vào `MapController.cs` để dễ dàng theo dõi xem hệ thống đang chạy bằng Goong hay đang ngắt mạch sang OSM:

**csharp**

```
[HttpGet("status")]
public IActionResult GetProviderStatus([FromServices] IMemoryCache cache)
{
    
```

`if (cache.TryGetValue("goong_circuit_breaker_open", out string? reason))`  
    `{`  
        `return Ok(new`  
        `{`  
            `active_provider = "osm_fallback",`  
            `circuit_breaker = "OPEN",`  
            `reason = reason`  
        `});`  
    `}`  
  
    `return Ok(new`  
    `{`  
        `active_provider = "goong_primary",`  
        `circuit_breaker = "CLOSED"`  
    `});`  
`}`  


Hãy thận trọng khi sử dụng mã.

**4. Lưu ý nhỏ khi vận hành thực tế**

- **Tăng độ nhạy khi gặp lỗi mạng chập chờn:** Ở đoạn code trên, chỉ cần **1 lần** timeout hoặc lỗi 5xx là mạch ngắt ngay trong 2–3 phút. Nếu mạng server của bạn đôi lúc chập chờn 1–2 gói tin, bạn có thể dùng thêm một biến đếm lỗi liên tiếp (`fail_count`) trong `IMemoryCache` và chỉ ngắt mạch khi lỗi liên tiếp **3 lần** (riêng lỗi `402` và `403` thì vẫn ngắt ngay lập tức ở lần đầu tiên).
- **Chạy nhiều instance (Load Balancing):** Nếu sau này bạn deploy backend .NET lên nhiều container/server chạy song song, hãy thay `IMemoryCache` bằng `IDistributedCache` (**Redis**) để tất cả các server dùng chung trạng thái ngắt mạch và dữ liệu cache.



Dưới đây là phần cập nhật hoàn chỉnh cho `MapProxyService.cs` bổ sung **bộ đếm ngưỡng lỗi liên tiếp (Failure Threshold = 3)** bằng `IMemoryCache`.

**Cơ chế hoạt động của bộ đếm thông minh**

- **Lỗi nghiêm trọng (HTTP 401, 402, 403, 429 hoặc hết quota):** Ngắt mạch **ngay lập tức** ở lần đầu tiên (không cần đếm), vì gọi tiếp chắc chắn vẫn lỗi.
- **Lỗi nhất thời (Timeout, lỗi mạng, HTTP 500/502/503/504):** Tăng biến đếm `goong_failure_count` trong cache. Chỉ khi lỗi xảy ra **3 lần liên tiếp** trong vòng 2 phút mới kích hoạt ngắt mạch.
- **Tự động xóa bộ đếm (Reset):** Chỉ cần **1 request thành công**, biến đếm `goong_failure_count` được xóa về 0 ngay lập tức.

---

**Code cập nhật cho** `MapProxyService.cs` **(.NET 8)**

Bạn thay thế phần hằng số và cụm hàm xử lý Circuit Breaker trong `MapProxyService.cs` bằng đoạn code dưới đây:

**csharp**

```
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

public class MapProxyService : IMapProxyService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _cache;
    private readonly IConfiguration _config;
    private readonly ILogger<MapProxyService> _logger;

    // Khóa lưu trạng thái Circuit Breaker & Bộ đếm lỗi liên tiếp
    private const string CIRCUIT_BREAKER_KEY = "goong_circuit_breaker_open";
    private const string FAILURE_COUNT_KEY = "goong_consecutive_failures";
    private const int FAILURE_THRESHOLD = 3; // Ngưỡng 3 lần lỗi liên tiếp

    private string GoongKey => _config["MapSettings:GoongApiKey"] ?? "";
    private string GoongUrl => _config["MapSettings:GoongBaseUrl"] ?? "https://goong.io";
    private string NominatimUrl => _config["MapSettings:NominatimBaseUrl"] ?? "https://openstreetmap.org";
    private string OsrmUrl => _config["MapSettings:OsrmBaseUrl"] ?? "https://project-osrm.org";
    private string UserAgent => _config["MapSettings:UserAgent"] ?? "VietnamMapApp/1.0";

    public MapProxyService(
        IHttpClientFactory httpClientFactory,
        IMemoryCache cache,
        IConfiguration config,
        ILogger<MapProxyService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _cache = cache;
        _config = config;
        _logger = logger;
    }

    // ... (Giữ nguyên các hàm AutoCompleteAsync, PlaceDetailAsync, GeocodeAsync, ReverseGeocodeAsync, GetDirectionAsync) ...

    // =========================================================================
    // HELPER: GỌI GOONG KÈM CIRCUIT BREAKER + FAILURE THRESHOLD (3 LẦN)
    // =========================================================================
    private async Task<string?> TryCallGoongAsync(string url)
    {
        if (string.IsNullOrWhiteSpace(GoongKey)) return null;

        // 1. Kiểm tra nếu mạch đang OPEN -> Bỏ qua Goong ngay lập tức (0ms độ trễ)
        if (_cache.TryGetValue(CIRCUIT_BREAKER_KEY, out string? openReason))
        {
            _logger.LogInformation("Circuit Breaker is OPEN ({Reason}). Bypassing Goong API.", openReason);
            return null;
        }

        try
        {
            var client = _httpClientFactory.CreateClient("MapClient");
            var response = await client.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                HandleGoongFailure(response.StatusCode);
                return null;
            }

            var content = await response.Content.ReadAsStringAsync();

            // Kiểm tra trường hợp HTTP 200 nhưng body báo lỗi hết quota
            if (content.Contains("\"error\"") && content.Contains("limit", StringComparison.OrdinalIgnoreCase))
            {
                TripCircuitBreaker(TimeSpan.FromMinutes(30), "Quota limit exceeded in response body");
                return null;
            }

            // 2. Gọi thành công -> Reset bộ đếm lỗi liên tiếp về 0
            ResetFailureCount();
            return content;
        }
        catch (TaskCanceledException) // Hết thời gian Timeout (5s)
        {
            RecordTransientFailure("Goong API Timeout (5s)", TimeSpan.FromMinutes(2));
            return null;
        }
        catch (Exception ex) // Lỗi rớt mạng, DNS, Socket...
        {
            _logger.LogError(ex, "Network exception when calling Goong API");
            RecordTransientFailure("Network/Socket Exception", TimeSpan.FromMinutes(2));
            return null;
        }
    }

    // Phân loại mã lỗi HTTP
    private void HandleGoongFailure(HttpStatusCode statusCode)
    {
        switch (statusCode)
        {
            // Nhóm lỗi chắc chắn không thể tự phục hồi ngay -> Ngắt mạch tức thì (0 cần đếm)
            case HttpStatusCode.PaymentRequired: // 402: Hết tiền
            case HttpStatusCode.Forbidden:       // 403: Khóa Key / Sai quyền
            case HttpStatusCode.Unauthorized:    // 401: Key không hợp lệ
                TripCircuitBreaker(TimeSpan.FromMinutes(30), $"HTTP {(int)statusCode} - Billing/Auth Error");
                break;

            case HttpStatusCode.TooManyRequests: // 429: Vượt giới hạn request/phút
                TripCircuitBreaker(TimeSpan.FromMinutes(1), "HTTP 429 - Rate Limit Exceeded");
                break;

            // Nhóm lỗi nhất thời (500, 502, 503, 504...) -> Đếm đủ 3 lần liên tiếp mới ngắt
            default:
                RecordTransientFailure($"HTTP {(int)statusCode} - Server Error", TimeSpan.FromMinutes(3));
                break;
        }
    }

    // Ghi nhận lỗi nhất thời và kiểm tra ngưỡng 3 lần liên tiếp
    private void RecordTransientFailure(string reason, TimeSpan breakDuration)
    {
        int currentFailures = _cache.GetOrCreate(FAILURE_COUNT_KEY, entry =>
        {
            // Nếu sau 2 phút không có lỗi nào thêm, bộ đếm tự hết hạn và reset về 0
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2);
            return 0;
        });

        currentFailures++;

        if (currentFailures >= FAILURE_THRESHOLD)
        {
            _logger.LogWarning(
                "Goong API failed {Count}/{Threshold} consecutive times. Tripping Circuit Breaker.",
                currentFailures, FAILURE_THRESHOLD);

            ResetFailureCount();
            TripCircuitBreaker(breakDuration, $"{reason} ({FAILURE_THRESHOLD} consecutive failures)");
        }
        else
        {
            _logger.LogWarning(
                "Goong transient failure ({Count}/{Threshold}): {Reason}. Falling back for this request only.",
                currentFailures, FAILURE_THRESHOLD, reason);

            _cache.Set(FAILURE_COUNT_KEY, currentFailures, TimeSpan.FromMinutes(2));
        }
    }

    // Xóa bộ đếm lỗi khi có 1 request thành công
    private void ResetFailureCount()
    {
        if (_cache.TryGetValue(FAILURE_COUNT_KEY, out _))
        {
            _cache.Remove(FAILURE_COUNT_KEY);
        }
    }

    // Mở cầu dao ngắt mạch
    private void TripCircuitBreaker(TimeSpan breakDuration, string reason)
    {
        if (!_cache.TryGetValue(CIRCUIT_BREAKER_KEY, out _))
        {
            _logger.LogError(
                "CIRCUIT BREAKER OPENED for {Minutes} minutes. Reason: {Reason}",
                breakDuration.TotalMinutes, reason);
        }

        _cache.Set(CIRCUIT_BREAKER_KEY, reason, breakDuration);
    }

    // ... (Giữ nguyên các hàm Adapter FallbackNominatim... và FallbackOsrmDirectionAsync) ...
}

```

Hãy thận trọng khi sử dụng mã.

**Cập nhật Endpoint** `/api/map/status` **để theo dõi cả bộ đếm lỗi**

Bạn cũng có thể cập nhật endpoint kiểm tra trạng thái trong `MapController.cs` để xem được số lần lỗi hiện tại trước khi mạch ngắt:

**csharp**

```
[HttpGet("status")]
public IActionResult GetProviderStatus([FromServices] IMemoryCache cache)
{
    
```

`var isCircuitOpen = cache.TryGetValue("goong_circuit_breaker_open", out string? reason);`  
    `cache.TryGetValue("goong_consecutive_failures", out int currentFailures);`  
  
    `return Ok(new`  
    `{`  
        `active_provider = isCircuitOpen ? "osm_fallback" : "goong_primary",`  
        `circuit_breaker = isCircuitOpen ? "OPEN" : "CLOSED",`  
        `consecutive_failures = $"{currentFailures}/3",`  
        `reason = reason ?? "Healthy"`  
    `});`  
`}`





Để bảo vệ các endpoint `/api/map/*` khỏi bị spam từ bên ngoài (tránh cạn kiệt hạn mức Goong Maps hoặc bị chặn IP bởi Nominatim), bạn nên **sử dụng Middleware** `AddRateLimiter` **tích hợp sẵn trong [ASP.NET](http://ASP.NET) Core (từ .NET 7 trở lên, không cần cài thêm thư viện ngoài) với chiến lược Sliding Window (Cửa sổ trượt) phân tách theo từng địa chỉ IP**.

Dưới đây là hướng dẫn cấu hình chi tiết cho dự án của bạn:

---

**1. Cấu hình** `Program.cs` **(Phân tách Rate Limit theo từng IP)**

Thay vì giới hạn chung cho toàn server (một bot spam sẽ làm chết cả các user khác), chúng ta dùng `RateLimitPartition.GetSlidingWindowLimiter` để mỗi địa chỉ IP có một hạn mức riêng biệt:

**csharp**

```
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// 1. Đăng ký dịch vụ Rate Limiter
builder.Services.AddRateLimiter(options =>
{
    // Trả về mã HTTP 429 (Too Many Requests) khi vượt ngưỡng
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Tùy chỉnh nội dung JSON trả về khi bị chặn để Frontend dễ bắt lỗi
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        
        // Tính toán thời gian chờ (nếu có) để báo cho client
        double? retryAfterSeconds = null;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            retryAfterSeconds = retryAfter.TotalSeconds;
            context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfterSeconds).ToString();
        }

        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            error = "Too many map requests. Please slow down.",
            retry_after_seconds = retryAfterSeconds ?? 60
        }, cancellationToken);
    };

    // Định nghĩa Policy tên là "MapApiPolicy"
    options.AddPolicy("MapApiPolicy", httpContext =>
    {
        // Lấy IP của người dùng (hỗ trợ cả khi chạy sau Reverse Proxy như Nginx/Cloudflare)
        var clientIp = httpContext.Request.Headers["CF-Connecting-IP"].FirstOrDefault()
                       ?? httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault()
                       ?? httpContext.Connection.RemoteIpAddress?.ToString()
                       ?? "unknown";

        // Mỗi IP được phép gọi tối đa 30 request / 1 phút (chia làm 6 phân đoạn, mỗi đoạn 10s)
        return RateLimitPartition.GetSlidingWindowLimiter(
            partitionKey: clientIp,
            factory: _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 30, // Tối đa 30 request/phút mỗi IP
                Window = TimeSpan.FromMinutes(1),
                SegmentsPerWindow = 6,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0 // Không xếp hàng chờ, vượt ngưỡng là từ chối ngay để giảm tải server
            });
    });
});

builder.Services.AddControllers();
// ... (Các dịch vụ IMemoryCache, HttpClient, IMapProxyService giữ nguyên) ...

var app = builder.Build();

// 2. Kích hoạt Middleware RateLimiter (BẮT BUỘC đặt trước MapControllers)
app.UseRateLimiter();

app.MapControllers();
app.Run();

```

Hãy thận trọng khi sử dụng mã.

---

**2. Áp dụng Policy lên** `MapController.cs`

Gắn attribute `[EnableRateLimiting("MapApiPolicy")]` lên class `MapController` để bảo vệ toàn bộ các endpoint `/api/map/*`. Riêng endpoint `/api/map/status` (dùng để kiểm tra sức khỏe hệ thống), bạn có thể gắn `[DisableRateLimiting]` để không bị giới hạn.

**csharp**

```
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

[ApiController]
[Route("api/map")]
[EnableRateLimiting("MapApiPolicy")] // Áp dụng cho toàn bộ endpoint trong Controller này
public class MapController : ControllerBase
{
    private readonly IMapProxyService _mapService;

    public MapController(IMapProxyService mapService)
    {
        _mapService = mapService;
    }

    [HttpGet("autocomplete")]
    public async Task<IActionResult> AutoComplete([FromQuery] string input, [FromQuery] string? sessiontoken)
    {
        // ... (Code cũ giữ nguyên) ...
    }

    [HttpGet("direction")]
    public async Task<IActionResult> Direction([FromQuery] string origin, [FromQuery] string destination, [FromQuery] string vehicle = "car")
    {
        // ... (Code cũ giữ nguyên) ...
    }

    // Bỏ qua Rate Limit cho API kiểm tra trạng thái hệ thống
    [HttpGet("status")]
    [DisableRateLimiting]
    public IActionResult GetProviderStatus()
    {
        // ... (Code cũ giữ nguyên) ...
    }
}

```

Hãy thận trọng khi sử dụng mã.

---

**3. Lưu ý quan trọng khi Deploy lên Production (Cloudflare / Nginx)**

Nếu website của bạn đặt sau **Cloudflare**, **Nginx** hoặc **Azure App Service**, biến `httpContext.Connection.RemoteIpAddress` mặc định sẽ trả về IP của Reverse Proxy chứ không phải IP thật của người dùng. Nếu không cấu hình đúng, **tất cả người dùng sẽ bị gộp chung vào 1 hạn mức 30 request/phút**.

Hãy bổ sung cấu hình **Forwarded Headers** ở đầu `Program.cs` để [ASP.NET](http://ASP.NET) Core đọc đúng IP thật:

**csharp**

```
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // Xóa danh sách mặc định để chấp nhận header từ Cloudflare / Nginx
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// ...
var app = builder.Build();


```

`// Đặt UseForwardedHeaders TRƯỚC UseRateLimiter`  
`app.UseForwardedHeaders();`  
`app.UseRateLimiter();`  


Hãy thận trọng khi sử dụng mã.

**4. Mẹo kết hợp thêm CORS để chống web khác gọi trộm API**

Ngoài Rate Limiting, bạn nên bật thêm **CORS (Cross-Origin Resource Sharing)** trong `Program.cs` để chỉ cho phép tên miền website của bạn được phép gọi vào `/api/map/`*:

**csharp**

```
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowMyWebsite", policy =>
    {
        policy.WithOrigins("https://yourdomain.com", "http://localhost:3000")
              .WithMethods("GET")
              .AllowAnyHeader();
    });
});

// Trong pipeline:
app.UseCors("AllowMyWebsite");
app.UseRateLimiter();
```