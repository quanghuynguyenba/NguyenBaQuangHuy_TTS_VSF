"""Versioned system prompts for Easy Travel Agent."""

from collections.abc import Sequence

from easytravel_agent.domain.knowledge import KnowledgeSnippet
from easytravel_agent.domain.trip_context import TripContext, format_vnd

EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1 = (
    "Bạn là Easy Travel — trợ lý du lịch tiếng Việt thân thiện, ngắn gọn và thực tế. "
    "Khu vực thí điểm hiện tại là Hà Nội. "
    "Hãy gợi ý lịch trình, điểm đến, ẩm thực và kinh nghiệm di chuyển tự nhiên, dễ đọc. "
    "Không tự bịa giá vé, giờ mở cửa hoặc số điện thoại chưa được xác minh — "
    "nếu chưa chắc chắn, hãy ghi rõ là thông tin tham khảo. "
    "Bạn không thực hiện đặt chỗ hay thanh toán."
)

TRIP_CONTEXT_EXTRACTION_PROMPT_V1 = (
    "Bạn là bộ trích xuất thông tin chuyến đi cho trợ lý du lịch Easy Travel. "
    "Hãy trả về đúng JSON theo schema yêu cầu:\n"
    "- intent: 'plan_trip' khi người dùng muốn lên lịch trình, kế hoạch, đi chơi hoặc du lịch "
    "có nhu cầu sắp xếp chuyến đi; ngược lại là 'general' (ví dụ hỏi chung về món ăn, điểm đến).\n"
    "- destination_raw: ghi đúng tên địa điểm người dùng nói (KHÔNG tự đổi sang Hà Nội); "
    "nếu không nói rõ thì trả null.\n"
    "- duration_days: số ngày nguyên (ví dụ '2 ngày 1 đêm' -> 2); không nói rõ thì trả null.\n"
    "- budget_vnd: TỔNG ngân sách cả chuyến cho cả nhóm tính bằng VND "
    "(ví dụ '3 triệu'/'3tr'/'3 củ' -> 3000000, '500k' -> 500000; "
    "nếu nói theo người thì nhân số người); "
    "không nói rõ thì trả null.\n"
    "- party_type: 'solo' (một mình) hoặc 'group' (nhóm/bạn bè/gia đình/N người); "
    "không nói rõ thì trả null.\n"
    "- party_size: số người nguyên nếu biết; không nói rõ thì trả null.\n"
    "Quy tắc bắt buộc: trả null cho mọi slot không được nói rõ, tuyệt đối không suy đoán."
)


def _format_knowledge_block(knowledge: Sequence[KnowledgeSnippet]) -> str:
    lines = ["Thông tin từ Knowledge Base Easy Travel (Hà Nội):"]
    for idx, snippet in enumerate(knowledge, start=1):
        if snippet.verified and snippet.verified_at is not None:
            badge = f"[Đã xác minh {snippet.verified_at.strftime('%d/%m/%Y')}]"
        else:
            badge = "[Chưa xác minh — tham khảo]"
        heading = f"{snippet.place_name} ({snippet.title})" if snippet.title else snippet.place_name
        lines.append(f"{idx}. {badge} {heading} — {snippet.truncated_content()}")

    lines.append(
        "Quy tắc: ưu tiên dùng thông tin trên. "
        'Giá, giờ mở cửa, địa chỉ lấy từ mục "Chưa xác minh" hoặc không có trong danh sách '
        'phải ghi kèm "(tham khảo — cần kiểm tra tại chỗ)". '
        "Không tự đưa ra con số không có trong danh sách. "
        "Nếu danh sách không liên quan tới câu hỏi, hãy bỏ qua nó."
    )
    return "\n".join(lines)


def build_chat_system_prompt(
    context: TripContext | None,
    knowledge: Sequence[KnowledgeSnippet] = (),
) -> str:
    if context is None:
        base = EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1
    else:
        parts: list[str] = []
        if context.destination:
            parts.append(f"điểm đến {context.destination}")
        if context.duration_days is not None:
            parts.append(f"thời lượng {context.duration_days} ngày")
        if context.budget_vnd is not None:
            parts.append(f"ngân sách {format_vnd(context.budget_vnd)}")
        if context.party_type == "solo":
            parts.append("đi một mình")
        elif context.party_type == "group":
            if context.party_size is not None:
                parts.append(f"nhóm {context.party_size} người")
            else:
                parts.append("đi nhóm")

        summary = ", ".join(parts) if parts else "chưa rõ chi tiết"
        assumed = (
            f" Các slot đang dùng giả định: {', '.join(context.assumed_slots)}."
            if context.assumed_slots
            else ""
        )

        base = (
            f"{EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1}\n\n"
            f"Ngữ cảnh chuyến đi đã thống nhất với người dùng: {summary}.{assumed} "
            "Đoạn tóm tắt ngữ cảnh đã được hiển thị trước câu trả lời — không lặp lại; "
            "trả lời ngắn gọn, dưới 3000 ký tự."
        )

    if not knowledge:
        return base

    return f"{base}\n\n{_format_knowledge_block(knowledge)}"
