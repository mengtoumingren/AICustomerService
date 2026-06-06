import { features } from "../../data/homepage-content";

export function FeatureSection() {
  return (
    <section className="bg-[#f6f8fa]">
      <div className="mx-auto max-w-[1280px] px-6 py-20 lg:py-28">
        {/* Section header */}
        <div className="mx-auto mb-16 max-w-[600px] text-center">
          <h2 className="text-[28px] font-bold tracking-[-0.03em] text-[#1f2328] lg:text-[32px]">
            强大而灵活
          </h2>
          <p className="mt-4 text-[15px] leading-7 text-[#656d76]">
            从知识管理到智能对话，全方位的客服解决方案
          </p>
        </div>

        {/* Feature Grid */}
        <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
          {features.map((feature) => (
            <div
              key={feature.title}
              className="rounded-xl border border-[#d0d7de] bg-white p-6 transition hover:shadow-md"
            >
              <div className="mb-4 flex h-10 w-10 items-center justify-center rounded-lg border border-[#d0d7de] bg-[#f6f8fa] text-[18px]">
                {feature.icon}
              </div>
              <h3 className="text-[15px] font-semibold text-[#1f2328]">
                {feature.title}
              </h3>
              <p className="mt-2 text-[14px] leading-6 text-[#656d76]">
                {feature.description}
              </p>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}
