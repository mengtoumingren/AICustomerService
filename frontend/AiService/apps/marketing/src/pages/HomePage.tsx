import { SeoHead } from "../components/SeoHead";
import { HeroSection } from "../components/marketing/HeroSection";
import { FeatureSection } from "../components/marketing/FeatureSection";
import { ScenarioSection } from "../components/marketing/ScenarioSection";
import { CTASection } from "../components/marketing/CTASection";
import { Footer } from "../components/marketing/Footer";
export function HomePage() {
  return (
    <>
      <SeoHead
        title="通用智能客服 - 为网站一键接入 AI 在线客服"
        description="为企业官网、教育平台、商品商城嵌入 AI 智能客服，访客随时「联系我们」获得即时响应，提升转化率与客户满意度。"
        image="/logo.png"
        url="/"
      />
      <HeroSection />
      <FeatureSection />
      <ScenarioSection />
      <CTASection />
      <Footer />
    </>
  );
}
