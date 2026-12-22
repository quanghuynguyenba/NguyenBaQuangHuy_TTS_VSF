# Easy Travel — Agent API Contract (v1)

Hợp đồng giao tiếp nội bộ giữa **.NET Product API** (`Shared.AgentClient`) và **Python AI Agent** (`easytravel_agent.api`).

## 1. Endpoints

| Method | Path | Xác thực | Mô tả |
| :--- | :--- | :--- | :--- |
| `GET` | `/health` | Không | Health check nội bộ Agent (`{"status":"ok","version":"<ver>"}`) |
| `POST` | `/v1/chat/stream` | `X-Internal-Token` | Stream phản hồi chat qua SSE (`text/event-stream`) |

## 2. Headers (`POST /v1/chat/stream`)

| Header | Bắt buộc | Mô tả |
| :--- | :--- | :--- |
| `Content-Type` | Có | `application/json` |
| `X-Internal-Token` | Có | Shared secret giữa .NET và Agent. So sánh constant-time. Thiếu hoặc sai → `401`. |
| `X-Request-Id` | Không | Correlation ID do .NET truyền sang để trace/log. |

## 3. Request body

```json
{
  "conversationId": "00000000-0000-0000-0000-000000000001",
  "locale": "vi-VN",
  "messages": [
    { "role": "user", "content": "Gợi ý lịch trình 1 ngày ở Hà Nội" }
  ]
}
```

### Ràng buộc validation (`422` khi vi phạm)
- `conversationId`: UUID hợp lệ.
- `locale`: chuỗi không rỗng (mặc định `"vi-VN"`).
- `messages`: tối thiểu `1`, tối đa `50` phần tử.
- `messages[*].role`: `"user"` hoặc `"assistant"`.
- `messages[*].content`: chuỗi không rỗng (sau `strip()`), tối đa `4000` ký tự.
- Phần tử cuối cùng của `messages` phải có `role = "user"`.

## 4. Response SSE (`200 OK`, `text/event-stream`)

Mỗi event cách nhau bởi một dòng trống (`\n\n`). Mọi stream đúng thứ tự: `delta`* và **kết thúc bằng đúng 1 event** `done` hoặc `error`.

### `event: delta`
```text
event: delta
data: {"text":"Xin chào "}
```

### `event: done`
```text
event: done
data: {"finishReason":"stop"}
```

### `event: error`
```text
event: error
data: {"code":"LLM_TIMEOUT","message":"Yêu cầu tới trợ lý AI quá thời gian.","retryable":true}
```

## 5. Mã lỗi

| HTTP / SSE | `code` | `retryable` | Khi nào |
| :--- | :--- | :--- | :--- |
| HTTP `401` | — | — | Thiếu hoặc sai `X-Internal-Token` (không mở stream) |
| HTTP `422` | `INVALID_REQUEST` | `false` | Request sai schema hoặc vi phạm ràng buộc |
| SSE `error` | `LLM_TIMEOUT` | `true` | LLM vượt `AGENT_LLM_TIMEOUT_SECONDS` hoặc client timeout |
| SSE `error` | `LLM_UNAVAILABLE` | `true` | Lỗi kết nối / `502` / `503` hoặc provider LLM không khả dụng |
| SSE `error` | `INTERNAL` | `false` | Lỗi không mong đợi khác hoặc payload SSE hỏng |

Body lỗi **không** được chứa stack trace, API key, hay token.

## 6. Quy tắc retry & timeout phía .NET (`Shared.AgentClient`)
- **Retry**: chỉ retry khi lỗi kết nối hoặc HTTP `502`/`503` **trước** khi nhận event đầu tiên (tối đa `MaxRetries`, mặc định `1`).
- **Không retry** sau khi đã nhận event đầu tiên.
- **Timeouts**:
  - `ConnectTimeoutSeconds` (mặc định `3s`)
  - `FirstEventTimeoutSeconds` (mặc định `20s`)
  - `IdleTimeoutSeconds` (mặc định `30s`)
- Mọi lỗi upstream / timeout / JSON hỏng đều được chuyển thành 1 `AgentStreamEvent.Error` (không ném exception ra ngoài).

## 7. Log an toàn
Không bao giờ log `messages[*].content`, `AGENT_GEMINI_API_KEY`, hoặc `X-Internal-Token`. Chỉ log `conversationId`, `requestId`, số lượng message, tổng độ dài ký tự, và thời gian xử lý.

## 8. Fixture dùng chung
Xem `contracts/agent/v1/`:
- `chat-request.json` — request mẫu
- `chat-stream-ok.sse` — transcript thành công khớp với `FakeLLMAdapter`
- `chat-stream-error.sse` — transcript có lỗi `LLM_TIMEOUT` giữa stream
- `chat-request-trip-context.json` — request mẫu kích hoạt slot filling (`plan_trip`)
- `chat-stream-context.sse` — transcript có event `context` trước `delta`

## 9. Mở rộng v1.1 — `tripContext` (tương thích ngược)
- Request `POST /v1/chat/stream` chấp nhận field tuỳ chọn `tripContext` (`destination`, `durationDays`, `budgetVnd`, `partyType`, `partySize`, `clarificationRounds`, `status`, `assumedSlots`). Vi phạm ràng buộc trả `422`.
- Khi intent là `plan_trip` (hoặc đã có `tripContext` trước đó), Agent phát đúng 1 event `context` **trước** `delta` đầu tiên:
  ```text
  event: context
  data: {"intent":"plan_trip","tripContext":{...},"missingSlots":["party"]}
  ```
- Log không ghi giá trị slot (`destination`, `budgetVnd`, `durationDays`, `partySize`); chỉ ghi `intent`, `context_status`, `missing_count`, `clarification_rounds`.

## Product API nội bộ cho Agent

Các endpoint nội bộ trên .NET `Host` dùng header `X-Internal-Token` (so sánh constant-time với `Agent:InternalToken` / `AGENT_INTERNAL_TOKEN`), **không** dùng cookie phiên khách. Không expose `/internal/*` ra internet trên môi trường production.

### `GET /internal/kb/maps/route`
- Query: `origin=lat,lng`, `destination=lat,lng`, `mode=car|bike|taxi` (mặc định `car`).
- `200 OK`: `{ "distanceMeters": 2310, "durationSeconds": 540, "polyline": "...", "provider": "goong" | "osm" }`.
- Lỗi: `400` (`INVALID_INPUT` / `INVALID_COORDINATES`), `401` (thiếu/sai token), `429` (`RATE_LIMITED`), `503` (`MAP_UNAVAILABLE`).

### `POST /internal/kb/search`
- Body: `{ "query": "Văn Miếu mở cửa mấy giờ?", "topK": 5 }` (`query` 1–500 ký tự, `topK` 1–10).
- `200 OK`: `{ "results": [{ "placeSlug", "placeName", "category", "area", "sourceType", "title", "content", "score", "verificationStatus", "verifiedAt", "updatedAt", "sourceUrls" }] }`.
- Lỗi: `400` (`INVALID_INPUT`), `401` (thiếu/sai token), `429` (`RATE_LIMITED`), `503` (`KB_SEARCH_UNAVAILABLE`).
- Log không ghi nội dung `query` hay `content`.
