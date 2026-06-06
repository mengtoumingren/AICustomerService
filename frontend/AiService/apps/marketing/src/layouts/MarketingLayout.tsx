import { Outlet, useLocation } from "react-router-dom";

import { Header } from "../components/marketing/Header";

export function MarketingLayout() {
  const location = useLocation();
  const isHome = location.pathname === "/";

  return (
    <div className="min-h-screen bg-[#fafbfc] text-[#1f2328]">
      <Header />
      <main>
        <Outlet />
      </main>
      {/* Footer is rendered inline in HomePage; other pages get it here */}
      {!isHome && (
        <footer className="border-t border-border-default bg-canvas-subtle">
          <div className="mx-auto max-w-[1280px] px-6 py-8">
            <p className="text-center text-[12px] text-fg-subtle">
              &copy; {new Date().getFullYear()} 通用智能客服. All rights reserved.
            </p>
          </div>
        </footer>
      )}
    </div>
  );
}
