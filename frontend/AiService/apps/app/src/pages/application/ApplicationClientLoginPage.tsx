import { type FormEvent, useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, PageHeader, SkeletonForm } from "@aiservice/ui";

import {
  getClientLoginConfig,
  upsertClientLoginConfig,
  getAllowedFramingDomains,
  updateAllowedFramingDomains,
  type ClientLoginConfigDto,
} from "../../features/applications/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { SectionCard, SurfaceCard } from "../shared/PageBlocks";

const DOMAIN_REGEX = /^https?:\/\/[a-zA-Z0-9][-a-zA-Z0-9.]*(:\d+)?(\/.*)?$/;
const WILDCARD_DOMAIN_REGEX = /^https?:\/\*\.([a-zA-Z0-9][-a-zA-Z0-9]*\.)+[a-zA-Z]{2,}$/;

function isValidDomain(domain: string): boolean {
  const trimmed = domain.trim();
  if (trimmed === "'self'" || trimmed === "'none'") return true;
  return DOMAIN_REGEX.test(trimmed) || WILDCARD_DOMAIN_REGEX.test(trimmed);
}

function createEmptyForm() {
  return {
    clientCode: "",
    clientName: "",
    clientSecret: "",
    authUrl: "",
    clientPageBaseUrl: "",
  };
}

function mapConfigToForm(config: ClientLoginConfigDto | null) {
  return {
    clientCode: config?.clientCode ?? "",
    clientName: config?.clientName ?? "",
    clientSecret: config?.clientSecret ?? "",
    authUrl: config?.authUrl ?? "",
    clientPageBaseUrl: config?.clientPageBaseUrl ?? "",
  };
}

export function ApplicationClientLoginPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const [form, setForm] = useState(createEmptyForm());
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [secretVisible, setSecretVisible] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  // Framing domains state
  const [domains, setDomains] = useState<string[]>([]);
  const [newDomain, setNewDomain] = useState("");
  const [domainsLoading, setDomainsLoading] = useState(true);
  const [domainsSaving, setDomainsSaving] = useState(false);
  const [domainError, setDomainError] = useState<string | null>(null);

  async function loadConfig() {
    setLoading(true);
    setErrorMessage(null);

    try {
      const result = await getClientLoginConfig(application.id);
      setForm(mapConfigToForm(result));
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "客户登录配置加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadConfig();
  }, [application.id]);

  useEffect(() => {
    let cancelled = false;

    async function loadFramingDomains() {
      setDomainsLoading(true);
      try {
        const result = await getAllowedFramingDomains(application.id);
        if (!cancelled) {
          setDomains(result ?? []);
        }
      } catch (error) {
        if (!cancelled) {
          setErrorMessage(resolveErrorMessage(error, "白名单加载失败，请稍后重试。"));
        }
      } finally {
        if (!cancelled) {
          setDomainsLoading(false);
        }
      }
    }

    void loadFramingDomains();
    return () => { cancelled = true; };
  }, [application.id]);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setSaving(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      const result = await upsertClientLoginConfig(application.id, form);
      setForm(mapConfigToForm(result));
      setSuccessMessage("客户登录配置已保存。");
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "保存客户登录配置失败，请稍后重试。"));
    } finally {
      setSaving(false);
    }
  }

  function handleAddDomain() {
    const trimmed = newDomain.trim();
    if (!trimmed) {
      setDomainError("请输入域名");
      return;
    }
    if (!isValidDomain(trimmed)) {
      setDomainError("域名格式无效。示例：https://example.com 或 https://*.example.com");
      return;
    }
    if (domains.includes(trimmed)) {
      setDomainError("该域名已在白名单中");
      return;
    }
    setDomains((prev) => [...prev, trimmed]);
    setNewDomain("");
    setDomainError(null);
  }

  function handleRemoveDomain(domain: string) {
    setDomains((prev) => prev.filter((d) => d !== domain));
  }

  async function handleSaveFramingDomains(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setDomainsSaving(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await updateAllowedFramingDomains(application.id, { domains });
      setSuccessMessage("嵌入域名白名单已更新。");
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "保存失败，请稍后重试。"));
    } finally {
      setDomainsSaving(false);
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title={`${application.name} · 客户登录配置`}
        description="维护客户侧接入当前应用所需的凭证编号、签名密钥和认证地址。"
        actions={
          <Button onClick={() => void loadConfig()} variant="secondary">
            刷新配置
          </Button>
        }
      />
      {errorMessage ? (
        <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}
      {successMessage ? (
        <div className="rounded-sm border border-[rgba(26,127,55,0.24)] bg-[rgba(26,127,55,0.08)] px-3 py-2 text-[12px] leading-5 text-success">
          {successMessage}
        </div>
      ) : null}
      <SectionCard description="配置客户登录所需的凭证编号、客户端名称、密钥和认证地址。" title="客户登录配置">
        {loading ? (
          <SkeletonForm fields={5} />
        ) : (
          <form className="space-y-4 px-4 py-4" onSubmit={handleSubmit}>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="client-login-code">
                凭证编号
              </label>
              <input
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="client-login-code"
                onChange={(event) => setForm((current) => ({ ...current, clientCode: event.target.value }))}
                required
                value={form.clientCode}
              />
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="client-login-name">
                客户端名称
              </label>
              <input
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="client-login-name"
                onChange={(event) => setForm((current) => ({ ...current, clientName: event.target.value }))}
                required
                value={form.clientName}
              />
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="client-login-secret">
                客户端密钥
              </label>
              <div className="relative">
                <input
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default pr-9 pl-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="client-login-secret"
                  onChange={(event) => setForm((current) => ({ ...current, clientSecret: event.target.value }))}
                  required
                  type={secretVisible ? "text" : "password"}
                  value={form.clientSecret}
                />
                <button
                  className="absolute right-2 top-1/2 -translate-y-1/2 text-[13px] text-fg-muted hover:text-fg-default"
                  onClick={() => setSecretVisible((v) => !v)}
                  tabIndex={-1}
                  title={secretVisible ? "隐藏密钥" : "显示密钥"}
                  type="button"
                >
                  {secretVisible ? "隐藏" : "显示"}
                </button>
              </div>
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="client-login-auth-url">
                认证地址
              </label>
              <input
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="client-login-auth-url"
                onChange={(event) => setForm((current) => ({ ...current, authUrl: event.target.value }))}
                placeholder="请输入认证地址，例如：https://your-domain.com/auth"
                required
                value={form.authUrl}
              />
            </div>
            <div>
              <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="client-login-page-base-url">
                客户端登录地址
              </label>
              <input
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="client-login-page-base-url"
                onChange={(event) => setForm((current) => ({ ...current, clientPageBaseUrl: event.target.value }))}
                placeholder="例如：https://app.your-domain.com/client"
                value={form.clientPageBaseUrl}
              />
              <p className="mt-1 text-[12px] text-fg-muted">
                即前端应用部署地址 + <code className="text-fg-default">/client</code>，用于构建客户登录入口的重定向地址。
              </p>
            </div>
            <div className="flex justify-end">
              <Button disabled={saving} type="submit" variant="primary">
                {saving ? "保存中..." : "保存客户登录配置"}
              </Button>
            </div>
          </form>
        )}
      </SectionCard>
      <SurfaceCard description="下面的说明用于和外部客户系统对接时直接对照配置项与请求约定。" title="对接说明">
        <div className="mt-4 space-y-4 text-[13px] leading-6 text-fg-default">
          <p>当前应用编码为 {application.appId}，客户系统发起登录时需要同时提供应用编码、凭证编号和签名。</p>
          <p>Applications.Host 会按“应用编码 + 凭证编号”定位登录配置，再使用客户端密钥校验签名，最后请求你填写的认证地址完成客户身份换取。</p>
          <div className="rounded-sm border border-border-default bg-canvas-subtle p-3 text-[12px] leading-6 text-fg-muted">
            <div>建议对接步骤：</div>
            <div>1. 在本页保存 clientCode、clientSecret 与 authUrl。</div>
            <div>2. 客户系统按约定生成 signature，并提交 appId、credentialCode、signature。</div>
            <div>3. Applications.Host 校验通过后，会再向 authUrl 发起一次服务端认证请求，换取 customerId 与 customerName。</div>
            <div>4. 认证地址返回 customerId 与 customerName 后，Applications.Host 会签发应用侧 access token。</div>
          </div>
          <div className="rounded-sm border border-border-default bg-canvas-subtle p-3 text-[12px] leading-6 text-fg-muted">
            <div className="font-semibold text-fg-default">签名规则</div>
            <div>加密方式：HMAC-SHA256。</div>
            <div>密钥：本页保存的 clientSecret。</div>
            <div>字符编码：UTF-8。</div>
            <div>输出格式：十六进制字符串，后端当前生成的是大写十六进制；校验时大小写不敏感。</div>
            <div>客户系统调用 Applications.Host 时，参与签名的原文固定为：</div>
            <div className="font-mono text-fg-default">{application.appId}:{form.clientCode || "你的凭证编号"}</div>
            <div>也就是把 appId、英文冒号、credentialCode 直接拼接，中间不要加空格、换行或额外分隔符。</div>
          </div>
          <div className="rounded-sm border border-border-default bg-canvas-subtle p-3 text-[12px] leading-6 text-fg-muted">
            <div className="font-semibold text-fg-default">登录入口页面路径</div>
            <div>客户系统在拿到 credentialCode 和 signature 后，应打开前端客户登录入口页面，而不是直接调用聊天页。</div>
            <div>前端登录入口相对路径固定为：</div>
            <div className="font-mono text-fg-default">/client/{application.appId}/login</div>
            <div>完整访问路径示例：</div>
            <div className="font-mono text-fg-default break-all">https://你的前端域名/client/{application.appId}/login?credentialCode={form.clientCode || "你的凭证编号"}&signature=按密钥生成的签名</div>
            <div>其中 query 参数固定包含 credentialCode 和 signature，页面会先调用客户登录接口换取 token，再自动跳转到 /client/{application.appId}/chat。</div>
            <div>如果希望服务结束后回到你的业务系统，可额外拼上 endCallbackUrl 参数，前端会在结束服务页提供返回按钮。</div>
            <div className="font-mono text-fg-default break-all">https://你的前端域名/client/{application.appId}/login?credentialCode={form.clientCode || "你的凭证编号"}&signature=按密钥生成的签名&endCallbackUrl=https%3A%2F%2F你的业务系统%2Fservice-ended</div>
          </div>
          <div className="rounded-sm border border-border-default bg-canvas-subtle p-3 text-[12px] leading-6 text-fg-muted">
            <div className="font-semibold text-fg-default">结束服务回调页</div>
            <div>客户侧结束服务后，前端会统一落到结束服务页，再由用户决定重新发起服务或返回外部系统。</div>
            <div>前端结束服务页相对路径固定为：</div>
            <div className="font-mono text-fg-default">/client/{application.appId}/service-ended</div>
            <div>页面会读取首次登录时带入的 endCallbackUrl，仅做前端跳转，不依赖后端回调。</div>
          </div>
          <div className="rounded-sm border border-border-default bg-canvas-default p-3 font-mono text-[12px] leading-6 text-fg-muted">
            <div>示例原文：</div>
            <div>{application.appId}:{form.clientCode || "demo-client-code"}</div>
            <div></div>
            <div>伪代码：</div>
            <div>signature = HMAC_SHA256_HEX_UPPER(clientSecret, `${"${appId}"}:${"${credentialCode}"}`)</div>
          </div>
          <div className="rounded-sm border border-border-default bg-canvas-default p-3 font-mono text-[12px] leading-6 text-fg-muted">
            <div>POST /applications-service/api/ClientAuth/login</div>
            <div>{`{`}</div>
            <div>  "appId": "{application.appId}",</div>
            <div>  "credentialCode": "{form.clientCode || "你的凭证编号"}",</div>
            <div>  "signature": "按密钥生成的签名"</div>
            <div>{`}`}</div>
          </div>
          <div className="rounded-sm border border-border-default bg-canvas-subtle p-3 text-[12px] leading-6 text-fg-muted">
            <div className="font-semibold text-fg-default">Applications.Host 调用 authUrl 时的请求体</div>
            <div>当上一步校验通过后，后端会向你配置的 authUrl 发送 POST JSON 请求，请求体固定为：</div>
          </div>
          <div className="rounded-sm border border-border-default bg-canvas-default p-3 font-mono text-[12px] leading-6 text-fg-muted">
            <div>{`{`}</div>
            <div>  "appId": "{application.appId}",</div>
            <div>  "credentialCode": "{form.clientCode || "你的凭证编号"}",</div>
            <div>  "signature": "HMAC_SHA256_HEX_UPPER(clientSecret, credentialCode)"</div>
            <div>{`}`}</div>
          </div>
          <div className="rounded-sm border border-border-default bg-canvas-subtle p-3 text-[12px] leading-6 text-fg-muted">
            <div>注意：这里的第二次签名原文不是 appId:credentialCode，而是只对 credentialCode 本身做 HMAC-SHA256。</div>
            <div>也就是：</div>
            <div className="font-mono text-fg-default">signature = HMAC_SHA256_HEX_UPPER(clientSecret, credentialCode)</div>
          </div>
          <div className="rounded-sm border border-border-default bg-canvas-subtle p-3 text-[12px] leading-6 text-fg-muted">
            <div className="font-semibold text-fg-default">authUrl 需要返回的 JSON</div>
            <div>认证地址返回 HTTP 200，并返回下面结构即可：</div>
          </div>
          <div className="rounded-sm border border-border-default bg-canvas-default p-3 font-mono text-[12px] leading-6 text-fg-muted">
            <div>{`{`}</div>
            <div>  "customerId": "external-user-001",</div>
            <div>  "customerName": "张三"</div>
            <div>{`}`}</div>
          </div>
          <div className="rounded-sm border border-border-default bg-canvas-subtle p-3 text-[12px] leading-6 text-fg-muted">
            <div className="font-semibold text-fg-default">Node.js 示例</div>
          </div>
          <div className="rounded-sm border border-border-default bg-canvas-default p-3 font-mono text-[12px] leading-6 text-fg-muted overflow-x-auto">
            <div>import crypto from "node:crypto";</div>
            <div></div>
            <div>function sign(secret: string, payload: string) {` {`}</div>
            <div>  return crypto.createHmac("sha256", secret).update(payload, "utf8").digest("hex").toUpperCase();</div>
            <div>{`}`}</div>
            <div></div>
            <div>const appId = "{application.appId}";</div>
            <div>const credentialCode = "{form.clientCode || "你的凭证编号"}";</div>
            <div>const clientSecret = "{form.clientSecret || "你的客户端密钥"}";</div>
            <div>const signature = sign(clientSecret, `${"${appId}"}:${"${credentialCode}"}`);</div>
          </div>
          <div className="rounded-sm border border-border-default bg-canvas-subtle p-3 text-[12px] leading-6 text-fg-muted">
            <div className="font-semibold text-fg-default">对接注意事项</div>
            <div>1. credentialCode 必须与本页保存的 clientCode 完全一致，当前后端使用区分大小写的精确比较。</div>
            <div>2. 外部系统提交给登录接口时，签名原文必须是 appId:credentialCode；不要误写成只签 credentialCode。</div>
            <div>3. 你自己的 authUrl 接口在校验后端回调时，应使用只包含 credentialCode 的签名原文。</div>
            <div>4. authUrl 返回内容必须是标准 JSON，且至少包含 customerId、customerName 两个字段。</div>
            <div>5. authUrl 只要返回非 2xx，Applications.Host 当前会直接视为认证失败。</div>
          </div>
        </div>
      </SurfaceCard>
      <SectionCard description="管理允许将本应用嵌入为 iframe 的外部域名。配置后，只有白名单中的域名可以 frame 加载本应用。" title="嵌入域名白名单">
        <form className="space-y-4 px-4 py-4" onSubmit={handleSaveFramingDomains}>
          <div>
            <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default">
              当前白名单
            </label>
            {domainsLoading ? (
              <div className="text-[13px] text-fg-muted">加载中...</div>
            ) : domains.length === 0 ? (
              <div className="rounded-sm border border-dashed border-border-default px-4 py-6 text-center text-[13px] text-fg-muted">
                暂无自定义域名。应用仅允许同源嵌入（frame-ancestors 'self'）。
              </div>
            ) : (
              <ul className="divide-y divide-border-default rounded-sm border border-border-default">
                {domains.map((domain) => (
                  <li
                    className="flex items-center justify-between px-4 py-3 text-[13px]"
                    key={domain}
                  >
                    <code className="text-fg-default">{domain}</code>
                    <Button
                      onClick={() => handleRemoveDomain(domain)}
                      type="button"
                      variant="danger"
                    >
                      删除
                    </Button>
                  </li>
                ))}
              </ul>
            )}
          </div>
          <div>
            <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="framing-domain-input">
              添加域名
            </label>
            <div className="flex gap-2">
              <input
                className="h-9 flex-1 rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                id="framing-domain-input"
                onChange={(event) => {
                  setNewDomain(event.target.value);
                  setDomainError(null);
                }}
                onKeyDown={(event) => {
                  if (event.key === "Enter") {
                    event.preventDefault();
                    handleAddDomain();
                  }
                }}
                placeholder="https://example.com"
                type="text"
                value={newDomain}
              />
              <Button onClick={handleAddDomain} type="button" variant="secondary">
                添加
              </Button>
            </div>
            {domainError ? (
              <p className="mt-1 text-[12px] text-danger">{domainError}</p>
            ) : (
              <p className="mt-1 text-[12px] text-fg-muted">
                支持完整 URL（https://example.com）或通配符子域名（https://*.example.com）
              </p>
            )}
          </div>
          <div className="flex justify-end border-t border-border-default pt-4">
            <Button disabled={domainsSaving || domainsLoading} type="submit" variant="primary">
              {domainsSaving ? "保存中..." : "保存白名单"}
            </Button>
          </div>
        </form>
      </SectionCard>
    </div>
  );
}