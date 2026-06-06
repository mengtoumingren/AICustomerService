# 后端统一返回格式说明

## 1. 适用范围

当前通过网关暴露给前端的 REST API，统一使用 `Frameworks.Api` 输出响应。适用于：

- identity-service
- teams-service
- applications-service
- agents-service
- conversation-service
- knowledgebase-service

前端默认通过 [apps/app/src/lib/http.ts](../apps/app/src/lib/http.ts) 发起请求，并在 [apps/app/src/lib/api-response.ts](../apps/app/src/lib/api-response.ts) 中统一解包。

## 2. 统一响应结构

所有 JSON 响应统一为：

```json
{
  "success": true,
  "code": 200,
  "message": "OK",
  "data": {},
  "errors": null,
  "traceId": "0HN123ABC456DEF"
}
```

字段说明：

- `success`: 业务是否成功。
- `code`: HTTP 状态码镜像，便于前端和日志统一判断。
- `message`: 前端优先展示的提示文案。
- `data`: 成功时的业务数据；无返回体时通常为 `null`。
- `errors`: 校验错误或补充错误信息。
- `traceId`: 当前请求链路标识，便于日志排查。

## 3. 成功响应示例

### 3.1 返回 DTO

```json
{
  "success": true,
  "code": 200,
  "message": "OK",
  "data": {
    "accessToken": "...",
    "refreshToken": "..."
  },
  "errors": null,
  "traceId": "0HN123ABC456DEF"
}
```

### 3.2 无业务数据

```json
{
  "success": true,
  "code": 200,
  "message": "OK",
  "data": null,
  "errors": null,
  "traceId": "0HN123ABC456DEF"
}
```

## 4. 失败响应示例

### 4.1 业务异常

```json
{
  "success": false,
  "code": 400,
  "message": "Invalid credentials.",
  "data": null,
  "errors": null,
  "traceId": "0HN123ABC456DEF"
}
```

### 4.2 资源不存在

```json
{
  "success": false,
  "code": 404,
  "message": "NotFound",
  "data": null,
  "errors": null,
  "traceId": "0HN123ABC456DEF"
}
```

说明：如果控制器直接返回 `NotFound()`、`BadRequest()`、`Unauthorized()` 这类结果，但没有显式传 message，框架会回退到默认状态文本。

### 4.3 模型校验失败

```json
{
  "success": false,
  "code": 400,
  "message": "Validation failed.",
  "data": null,
  "errors": {
    "Account": [
      "The Account field is required."
    ],
    "Password": [
      "The Password field is required."
    ]
  },
  "traceId": "0HN123ABC456DEF"
}
```

## 5. 前端联调约定

### 5.1 成功场景

前端请求层已经自动完成 envelope 解包。页面和业务模块拿到的仍然是原始 DTO，而不是整个响应包。

例如：

```ts
const user = await authenticatedRequestJson<AuthUser>("/identity-service/api/user/me");
```

这里的 `user` 直接等于 `data` 字段。

### 5.2 失败场景

前端请求层会把失败响应转成 `ApiError`，其中：

- `error.status` 对应 `code`
- `error.message` 对应后端返回的 `message`
- `error.data` 保留完整响应包，便于读取 `errors` 和 `traceId`

页面层统一通过 [apps/app/src/lib/error-message.ts](../apps/app/src/lib/error-message.ts) 取文案，默认直接显示后端 `message`。

```ts
setErrorMessage(resolveErrorMessage(error, "请求失败，请稍后重试。"));
```

## 6. 后端新增接口约束

后续新增控制器接口时，遵循以下约束：

- 成功响应直接返回 `Ok(dto)`、`Ok()`、`NotFound()`、`BadRequest("...")` 等标准 MVC 结果即可，由 `Frameworks.Api` 统一包装。
- 不要在页面联调接口里手工拼额外 JSON 包装。
- 需要给前端展示的错误文案，应优先通过异常消息或 `BadRequest("...")` 直接提供。
- 需要排查链路问题时，优先结合 `traceId` 查服务日志。

## 7. 当前实现位置

后端统一响应实现位于：

- [backend/AiService/frameworks/Frameworks.Api/ApiResponse.cs](../../backend/AiService/frameworks/Frameworks.Api/ApiResponse.cs)
- [backend/AiService/frameworks/Frameworks.Api/ApiResponseResultFilter.cs](../../backend/AiService/frameworks/Frameworks.Api/ApiResponseResultFilter.cs)
- [backend/AiService/frameworks/Frameworks.Api/ApiExceptionFilter.cs](../../backend/AiService/frameworks/Frameworks.Api/ApiExceptionFilter.cs)
- [backend/AiService/frameworks/Frameworks.Api/ApiControllerServiceCollectionExtensions.cs](../../backend/AiService/frameworks/Frameworks.Api/ApiControllerServiceCollectionExtensions.cs)