import { SeoHead } from "../components/SeoHead";
import { useNavigate } from "react-router-dom";

import { Button } from "@aiservice/ui";

export function NotFoundPage() {
  const navigate = useNavigate();

  return (
    <div className="flex min-h-[calc(100vh-64px)] flex-col items-center justify-center px-6 text-center">
      <SeoHead title="页面未找到" description="您访问的页面不存在或已被移除。" />
      <div className="mb-6 text-[80px] font-bold text-accent">404</div>
      <h1 className="mb-3 text-[24px] font-semibold text-fg-default">
        页面未找到
      </h1>
      <p className="mb-8 max-w-md text-[14px] leading-6 text-fg-muted">
        您访问的页面不存在或已被移除。请检查链接是否正确，或返回首页。
      </p>
      <Button variant="primary" className="h-10 px-6" onClick={() => navigate("/")}>
        返回首页
      </Button>
    </div>
  );
}
