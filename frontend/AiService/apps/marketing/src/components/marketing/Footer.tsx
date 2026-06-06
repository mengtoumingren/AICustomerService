import { useNavigate } from "react-router-dom";

export function Footer() {
  const navigate = useNavigate();

  return (
    <footer className="border-t border-[#d0d7de] bg-[#f6f8fa]">
      <div className="mx-auto max-w-[1280px] px-6 py-16 lg:py-20">
        <div className="grid gap-10 md:grid-cols-4">
          {/* Brand */}
          <div className="md:col-span-1">
            <button
              className="flex items-center gap-2 text-[15px] font-semibold text-[#1f2328]"
              onClick={() => navigate("/")}
            >
              <div className="inline-flex h-7 w-7 items-center justify-center rounded-lg border border-[#d0d7de] bg-gradient-to-br from-[#3b82f6] to-[#60a5fa] text-[10px] font-bold text-white">
                A
              </div>
              通用智能客服
            </button>
            <p className="mt-4 text-[13px] leading-6 text-[#656d76]">
              基于 AI 大语言模型的智能客服平台。
              <br />
              高效、智能、可扩展。
            </p>
          </div>

          {/* Product */}
          <div>
            <h4 className="mb-4 text-[12px] font-semibold uppercase tracking-[0.08em] text-[#8c959f]">
              产品
            </h4>
            <ul className="space-y-2.5">
              <li>
                <button
                  className="text-[14px] text-[#656d76] transition hover:text-[#1f2328]"
                  onClick={() => navigate("/docs/user-guide/admin/overview")}
                >
                  管理后台
                </button>
              </li>
              <li>
                <button
                  className="text-[14px] text-[#656d76] transition hover:text-[#1f2328]"
                  onClick={() => navigate("/docs/user-guide/client/overview")}
                >
                  客户端
                </button>
              </li>
            </ul>
          </div>

          {/* Documentation */}
          <div>
            <h4 className="mb-4 text-[12px] font-semibold uppercase tracking-[0.08em] text-[#8c959f]">
              文档
            </h4>
            <ul className="space-y-2.5">
              <li>
                <button
                  className="text-[14px] text-[#656d76] transition hover:text-[#1f2328]"
                  onClick={() => navigate("/docs/user-guide/admin/overview")}
                >
                  使用文档
                </button>
              </li>
              <li>
                <button
                  className="text-[14px] text-[#656d76] transition hover:text-[#1f2328]"
                  onClick={() => navigate("/docs/tech/custom-messages/overview")}
                >
                  技术文档
                </button>
              </li>
            </ul>
          </div>

          {/* About */}
          <div>
            <h4 className="mb-4 text-[12px] font-semibold uppercase tracking-[0.08em] text-[#8c959f]">
              关于
            </h4>
            <ul className="space-y-2.5">
              <li>
                <span className="text-[14px] text-[#656d76]">
                  v0.1.0
                </span>
              </li>
              <li>
                <span className="text-[14px] text-[#656d76]">
                  智能客服
                </span>
              </li>
            </ul>
          </div>
        </div>

        {/* Bottom */}
        <div className="mt-16 border-t border-[#d0d7de] pt-6">
          <p className="text-[12px] text-[#8c959f]">
            &copy; {new Date().getFullYear()} 通用智能客服.
          </p>
        </div>
      </div>
    </footer>
  );
}
