import { useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";

const NAV_ITEMS = [
  { label: "首页", href: "/" },
  { label: "案例中心", href: "/cases" },
  { label: "使用文档", href: "/docs/user-guide/admin/overview" },
  { label: "技术文档", href: "/docs/tech/custom-messages/overview" },
  { label: "产品动态", href: "/docs/news/product/core-features" },
  { label: "联系我们", href: "/docs/contact/contact/overview" },
] as const;

export function Header() {
  const location = useLocation();
  const navigate = useNavigate();
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);

  const isActive = (href: string) => {
    if (href === "/") return location.pathname === "/";
    return location.pathname.startsWith(href);
  };

  return (
    <header className="sticky top-0 z-30 border-b border-[#eaeef2] bg-white/80 backdrop-blur-lg">
      <div className="mx-auto flex h-14 max-w-[1280px] items-center justify-between px-6">
        {/* Logo */}
        <button
          className="flex items-center gap-2 text-[15px] font-semibold text-[#1f2328]"
          onClick={() => navigate("/")}
        >
          <div className="inline-flex h-7 w-7 items-center justify-center rounded-lg border border-[#d0d7de] bg-gradient-to-br from-[#3b82f6] to-[#60a5fa] text-[10px] font-bold text-white">
            A
          </div>
          通用智能客服
        </button>

        {/* Desktop Nav */}
        <nav className="hidden items-center gap-1 md:flex">
          {NAV_ITEMS.map((item) => (
            <button
              key={item.href}
              className={`rounded-lg px-3 py-1.5 text-[14px] font-medium transition-colors ${
                isActive(item.href)
                  ? "bg-[#ddf4ff] text-[#0969da]"
                  : "text-[#656d76] hover:bg-[#f6f8fa] hover:text-[#1f2328]"
              }`}
              onClick={() => navigate(item.href)}
            >
              {item.label}
            </button>
          ))}
        </nav>

        {/* Mobile Menu Button */}
        <button
          className="inline-flex h-8 w-8 items-center justify-center rounded-lg text-[#656d76] hover:bg-[#f6f8fa] hover:text-[#1f2328] md:hidden"
          onClick={() => setMobileMenuOpen(!mobileMenuOpen)}
        >
          <svg className="h-5 w-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            {mobileMenuOpen ? (
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
            ) : (
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M4 6h16M4 12h16M4 18h16" />
            )}
          </svg>
        </button>
      </div>

      {/* Mobile Menu */}
      {mobileMenuOpen && (
        <div className="border-t border-[#eaeef2] bg-white md:hidden">
          <nav className="flex flex-col gap-1 px-4 py-3">
            {NAV_ITEMS.map((item) => (
              <button
                key={item.href}
                className={`rounded-lg px-3 py-2.5 text-left text-[14px] font-medium transition-colors ${
                  isActive(item.href)
                    ? "bg-[#ddf4ff] text-[#0969da]"
                    : "text-[#656d76] hover:bg-[#f6f8fa]"
                }`}
                onClick={() => {
                  navigate(item.href);
                  setMobileMenuOpen(false);
                }}
              >
                {item.label}
              </button>
            ))}
          </nav>
        </div>
      )}
    </header>
  );
}
