import { scenarios } from "../../data/homepage-content";

const scenarioAccents: Record<string, { gradient: string; shadow: string }> = {
  "企业门户": {
    gradient: "from-[#dbeafe] to-[#eff6ff] text-[#2563eb]",
    shadow: "rgba(59,130,246,0.12)",
  },
  "教育门户": {
    gradient: "from-[#d1fae5] to-[#ecfdf5] text-[#059669]",
    shadow: "rgba(16,185,129,0.12)",
  },
  "商品门户": {
    gradient: "from-[#fef3c7] to-[#fffbeb] text-[#d97706]",
    shadow: "rgba(245,158,11,0.12)",
  },
};

export function ScenarioSection() {
  return (
    <section className="relative overflow-hidden bg-gradient-to-b from-white to-[#f6f8fa]">
      {/* Background glow */}
      <div className="pointer-events-none absolute inset-x-0 top-[-10%] flex justify-center">
        <div className="h-[600px] w-[800px] rounded-full bg-[radial-gradient(circle,rgba(59,130,246,0.05),transparent_60%)] blur-3xl" />
      </div>

      <div className="relative mx-auto max-w-[1280px] px-6 py-20 lg:py-28">
        {/* Section Header */}
        <div className="mx-auto mb-16 max-w-[600px] text-center">
          <span className="mb-4 inline-block text-[13px] font-semibold uppercase tracking-[0.12em] text-[#3b82f6]">
            在线咨询
          </span>
          <h2 className="text-[32px] font-bold leading-[1.2] tracking-[-0.03em] text-[#1f2328] lg:text-[40px]">
            让每个访客都能找到你
          </h2>
          <p className="mt-4 text-[16px] leading-7 text-[#656d76]">
            为网站嵌入智能在线客服，访客随时「联系我们」，即时响应不流失
          </p>
        </div>

        {/* Scenario Grid — 3 columns */}
        <div className="grid gap-6 md:grid-cols-3">
          {scenarios.map((scenario) => {
            const accent = scenarioAccents[scenario.title];

            return (
              <div
                key={scenario.title}
                className="group relative flex flex-col items-center rounded-2xl border border-[#d0d7de] bg-white px-8 pb-10 pt-12 text-center transition-all duration-300 hover:-translate-y-1 hover:border-transparent hover:shadow-xl"
              >
                {/* Icon */}
                <div
                  className={`flex h-16 w-16 items-center justify-center rounded-2xl bg-gradient-to-br ${accent?.gradient ?? "from-gray-100 to-gray-50"} text-[24px] shadow-sm transition-all duration-300 group-hover:scale-110 group-hover:shadow-md`}
                >
                  {scenario.icon}
                </div>

                <h3 className="mt-6 text-[18px] font-semibold text-[#1f2328]">
                  {scenario.title}
                </h3>
                <p className="mt-3 text-[14px] leading-7 text-[#656d76]">
                  {scenario.description}
                </p>

                {/* Bottom accent glow */}
                <div
                  className="pointer-events-none absolute inset-x-6 bottom-0 h-16 rounded-2xl opacity-0 blur-2xl transition-opacity duration-300 group-hover:opacity-100"
                  style={{ background: accent?.shadow?.replace("0.12", "0.15") }}
                />
              </div>
            );
          })}
        </div>
      </div>
    </section>
  );
}
