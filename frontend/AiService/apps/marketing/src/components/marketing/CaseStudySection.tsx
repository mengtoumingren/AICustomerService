import { caseStudies } from "../../data/homepage-content";

const extensionColors: Record<string, string> = {
  知识库: "bg-[#dbeafe] text-[#2563eb]",
  工具: "bg-[#d1fae5] text-[#059669]",
  技能: "bg-[#fef3c7] text-[#d97706]",
  消息插件: "bg-[#ede9fe] text-[#7c3aed]",
  门户嵌入: "bg-[#fce7f3] text-[#db2777]",
};

const extIcons: Record<string, string> = {
  知识库: "📚",
  工具: "🔧",
  技能: "⚙️",
  消息插件: "💬",
  门户嵌入: "🌐",
};

export function CaseStudySection() {
  return (
    <section className="relative overflow-hidden bg-white">
      {/* Background subtle pattern */}
      <div className="pointer-events-none absolute inset-0 bg-[radial-gradient(#e5e7eb_1px,transparent_1px)] [background-size:32px_32px] opacity-40" />

      <div className="relative mx-auto max-w-[1280px] px-6 py-20 lg:py-28">
        {/* Section Header */}
        <div className="mx-auto mb-16 max-w-[600px] text-center">
          <span className="mb-4 inline-block text-[13px] font-semibold uppercase tracking-[0.12em] text-[#3b82f6]">
            案例示例
          </span>
          <h2 className="text-[32px] font-bold leading-[1.2] tracking-[-0.03em] text-[#1f2328] lg:text-[40px]">
            扩展组合实战
          </h2>
          <p className="mt-4 text-[16px] leading-7 text-[#656d76]">
            通过消息插件、工具、技能和知识库的灵活组合，应对实际业务挑战
          </p>
        </div>

        {/* Case Study Cards */}
        <div className="space-y-12">
          {caseStudies.map((study, idx) => (
            <div
              key={study.id}
              className="group relative overflow-hidden rounded-2xl border border-[#d0d7de] bg-white transition-all duration-300 hover:-translate-y-1 hover:border-transparent hover:shadow-xl"
            >
              {/* Card inner — flex row, alternating direction */}
              <div
                className={`flex flex-col ${idx % 2 === 0 ? "lg:flex-row" : "lg:flex-row-reverse"}`}
              >
                {/* Image placeholders — multi-image gallery */}
                <div className="flex min-h-[240px] w-full flex-col items-center justify-center gap-3 bg-gradient-to-br from-[#f6f8fa] to-[#eaeef2] p-6 lg:w-1/2">
                  {study.screenshots.map((shot, i) => (
                    <div
                      key={i}
                      className="flex w-full max-w-[320px] items-center gap-3 rounded-xl bg-white px-4 py-3 shadow-sm"
                    >
                      {shot.url ? (
                        <img
                          src={shot.url}
                          alt={shot.description}
                          className="h-10 w-10 shrink-0 rounded-lg object-cover"
                        />
                      ) : (
                        <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-[#ddf4ff]">
                          <span className="text-[14px]">🖼️</span>
                        </div>
                      )}
                      <p className="text-[12px] leading-5 text-[#656d76]">{shot.description}</p>
                    </div>
                  ))}
                </div>

                {/* Content */}
                <div className="flex w-full flex-col justify-center px-8 py-8 lg:w-1/2 lg:px-10">
                  <h3 className="text-[22px] font-bold text-[#1f2328]">{study.title}</h3>

                  <div className="mt-4 space-y-3">
                    <div>
                      <span className="text-[12px] font-semibold uppercase tracking-[0.06em] text-[#8b949e]">
                        场景
                      </span>
                      <p className="mt-1 text-[14px] leading-7 text-[#656d76]">{study.scene}</p>
                    </div>
                    <div>
                      <span className="text-[12px] font-semibold uppercase tracking-[0.06em] text-[#8b949e]">
                        目标
                      </span>
                      <p className="mt-1 text-[14px] leading-7 text-[#656d76]">{study.goal}</p>
                    </div>
                  </div>

                  {/* Extension tags */}
                  <div className="mt-5 flex flex-wrap items-center gap-2">
                    <span className="mr-1 text-[12px] font-semibold text-[#8b949e]">使用扩展</span>
                    {study.extensions.map((ext) => (
                      <span
                        key={ext}
                        className={`inline-flex items-center gap-1 rounded-full px-3 py-1 text-[12px] font-medium ${extensionColors[ext] ?? "bg-gray-100 text-gray-600"}`}
                      >
                        <span>{extIcons[ext] ?? "•"}</span>
                        {ext}
                      </span>
                    ))}
                  </div>

                  {/* Highlights */}
                  <ul className="mt-4 space-y-1.5">
                    {study.highlights.map((h, i) => (
                      <li key={i} className="flex items-start gap-2 text-[13px] leading-6 text-[#656d76]">
                        <span className="mt-[5px] h-1.5 w-1.5 shrink-0 rounded-full bg-[#3b82f6]" />
                        {h}
                      </li>
                    ))}
                  </ul>
                </div>
              </div>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}
