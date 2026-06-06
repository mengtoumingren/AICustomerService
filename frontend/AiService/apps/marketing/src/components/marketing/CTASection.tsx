import { useNavigate } from "react-router-dom";
import { SITE_CONFIG } from "../../config/site-config";

export function CTASection() {
  const navigate = useNavigate();

  return (
    <section className="bg-[#f6f8fa]">
      <div className="mx-auto max-w-[1280px] px-6 py-20 lg:py-28">
        <div className="relative overflow-hidden rounded-2xl bg-gradient-to-br from-[#0969da] to-[#3b82f6] px-8 py-20 text-center lg:px-16">
          {/* Background glow */}
          <div className="pointer-events-none absolute -right-20 -top-20 h-72 w-72 rounded-full bg-[radial-gradient(circle,rgba(255,255,255,0.1),transparent_70%)] blur-3xl" />
          <div className="pointer-events-none absolute -bottom-20 -left-20 h-72 w-72 rounded-full bg-[radial-gradient(circle,rgba(255,255,255,0.08),transparent_70%)] blur-3xl" />

          <div className="relative">
            <h2 className="text-[28px] font-bold tracking-[-0.02em] text-white lg:text-[36px]">
              为你的网站接入智能在线客服
            </h2>
            <p className="mx-auto mt-4 max-w-[520px] text-[15px] leading-7 text-[rgba(255,255,255,0.8)]">
              无论是企业官网、教育平台还是商品商城，只需几行代码即可嵌入智能客服，让每一个访客都能随时联系到你。
            </p>
            <div className="mt-8 flex items-center justify-center gap-3">
              <button
                className="inline-flex h-11 items-center gap-2 rounded-full bg-white px-6 text-[14px] font-semibold text-[#0969da] transition hover:bg-[#e4e4e7]"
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
                className="inline-flex h-11 items-center gap-2 rounded-full border border-[rgba(255,255,255,0.3)] bg-transparent px-6 text-[14px] font-medium text-white transition hover:bg-[rgba(255,255,255,0.1)]"
                onClick={() => navigate("/docs/contact/contact/overview")}
              >
                联系销售
              </button>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
}
