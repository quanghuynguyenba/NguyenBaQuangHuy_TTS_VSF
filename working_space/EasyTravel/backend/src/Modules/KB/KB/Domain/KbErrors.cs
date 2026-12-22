using Shared.Kernel;

namespace KB.Domain;

public static class KbErrors
{
    public static readonly Error MapUnavailable = new(
        "MAP_UNAVAILABLE",
        "Dịch vụ bản đồ đang tạm gián đoạn. Bạn thử lại sau hoặc nhập địa chỉ thủ công nhé.");

    public static readonly Error MapPlaceNotFound = new(
        "MAP_PLACE_NOT_FOUND",
        "Không tìm thấy địa điểm này.");

    public static readonly Error InvalidCoordinates = new(
        "INVALID_COORDINATES",
        "Toạ độ không hợp lệ.");

    public static readonly Error InvalidInput = new(
        "INVALID_INPUT",
        "Thông tin tìm kiếm không hợp lệ.");

    public static readonly Error InvalidDataset = new(
        "INVALID_DATASET",
        "Bộ dữ liệu Knowledge Base không hợp lệ.");

    public static readonly Error EmbeddingFailed = new(
        "KB_EMBEDDING_FAILED",
        "Không tạo được embedding cho dữ liệu Knowledge Base.");

    public static readonly Error KbSearchUnavailable = new(
        "KB_SEARCH_UNAVAILABLE",
        "Dịch vụ tìm kiếm Knowledge Base đang tạm gián đoạn.");
}
