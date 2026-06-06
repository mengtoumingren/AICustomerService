import { useNavigate } from "react-router-dom";
import { SITE_CONFIG } from "../../config/site-config";

export function HeroSection() {
  const navigate = useNavigate();

  return (
    <section className="relative overflow-hidden">
      {/* Subtle blue glow */}
      <div className="pointer-events-none absolute inset-x-0 top-[-10%] flex justify-center">
        <div className="h-[500px] w-[500px] rounded-full bg-[radial-gradient(circle,rgba(59,130,246,0.06),transparent_60%)] blur-3xl" />
      </div>

      <div className="relative mx-auto max-w-[1280px] px-6 pb-32 pt-20 lg:pb-40 lg:pt-28">
        <div className="mx-auto max-w-[900px] text-center">
          {/* Eyebrow badge */}
          <div className="mb-8 inline-flex items-center gap-2 rounded-full border border-[#d0d7de] bg-white px-4 py-1.5 text-[13px] text-[#656d76]">
            AI 智能客服
          </div>

          {/* Main headline */}
          <h1 className="text-[48px] font-bold leading-[1.1] tracking-[-0.03em] text-[#1f2328] lg:text-[72px]">
            让 AI 为你服务
            <br />
            <span className="text-[#3b82f6]">
              智能客服，即刻开启
            </span>
          </h1>

          {/* Subtitle */}
          <p className="mx-auto mt-6 max-w-[600px] text-[17px] leading-7 text-[#656d76] lg:text-[18px]">
            为你的网站一键嵌入 AI 在线客服。访客点击「联系我们」，
            智能问答、产品咨询、售后引导全自动响应，不错过每一个潜在客户。
          </p>

          {/* CTA Buttons */}
          <div className="mt-10 flex items-center justify-center gap-3">
            <button
              className="inline-flex h-11 items-center gap-2 rounded-full bg-[#0969da] px-6 text-[14px] font-semibold text-white transition hover:bg-[#0550ae]"
              onClick={() => {
                const url = SITE_CONFIG.getStartedUrl;
                if (url.startsWith("http://") || url.startsWith("https://")) {
                  window.location.href = url;
                } else {
                  navigate(url);
                }
              }}
            >
              开始使用
              <svg className="h-4 w-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 5l7 7-7 7" />
              </svg>
            </button>
            <button
              className="inline-flex h-11 items-center gap-2 rounded-full border border-[#d0d7de] bg-transparent px-6 text-[14px] font-medium text-[#656d76] transition hover:bg-[#f6f8fa] hover:text-[#1f2328]"
              onClick={() => navigate("/docs/tech/custom-messages/overview")}
            >
              开发文档
            </button>
          </div>
        </div>
      </div>
    </section>
  );
}
