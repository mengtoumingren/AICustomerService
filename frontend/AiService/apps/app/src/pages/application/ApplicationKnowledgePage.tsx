import { type FormEvent, useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, PageHeader, SkeletonListRows } from "@aiservice/ui";

import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import {
  createKnowledgeCategory,
  deleteKnowledgeCategory,
  getKnowledgeCategoryTree,
  updateKnowledgeCategory,
  type KnowledgeCategoryTreeDto,
} from "../../features/knowledge/api";
import { SectionCard } from "../shared/PageBlocks";

function flattenCategories(nodes: KnowledgeCategoryTreeDto[], depth = 0): Array<KnowledgeCategoryTreeDto & { depth: number }> {
  return nodes.flatMap((node) => [
    { ...node, depth },
    ...flattenCategories(node.children, depth + 1),
  ]);
}

type CategoryModalState = {
  open: boolean;
  mode: "create" | "edit";
  categoryId: string | null;
  parentCode: string;
  name: string;
  description: string;
};

const maxCategoryDepth = 5;

export function ApplicationKnowledgePage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const appId = application.appId;
  const [categories, setCategories] = useState<KnowledgeCategoryTreeDto[]>([]);
  const [categoriesLoading, setCategoriesLoading] = useState(true);
  const [submittingCategory, setSubmittingCategory] = useState(false);
  const [selectedCategoryCode, setSelectedCategoryCode] = useState<string | null>(null);
  const [categoryModal, setCategoryModal] = useState<CategoryModalState>({
    open: false,
    mode: "create",
    categoryId: null,
    parentCode: "",
    name: "",
    description: "",
  });
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  const flattenedCategories = flattenCategories(categories);
  const creatableParentCategories = flattenedCategories.filter((category) => category.depth < maxCategoryDepth - 1);

  function canCreateChildCategory(category: KnowledgeCategoryTreeDto) {
    const flattenedCategory = flattenedCategories.find((item) => item.id === category.id);
    return (flattenedCategory?.depth ?? 0) < maxCategoryDepth - 1;
  }

  async function loadCategories() {
    setCategoriesLoading(true);

    try {
      const result = await getKnowledgeCategoryTree(appId);
      setCategories(result);

      if (selectedCategoryCode) {
        const exists = flattenCategories(result).some((item) => item.code === selectedCategoryCode);
        if (!exists) {
          setSelectedCategoryCode(null);
        }
      }
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "知识分类加载失败，请稍后重试。"));
    } finally {
      setCategoriesLoading(false);
    }
  }

  useEffect(() => {
    void loadCategories();
  }, [appId]);

  function openCreateCategory(parentCode = "") {
    setCategoryModal({
      open: true,
      mode: "create",
      categoryId: null,
      parentCode,
      name: "",
      description: "",
    });
  }

  function openEditCategory(category: KnowledgeCategoryTreeDto) {
    setCategoryModal({
      open: true,
      mode: "edit",
      categoryId: category.id,
      parentCode: category.code,
      name: category.name,
      description: category.description ?? "",
    });
  }

  function closeCategoryModal() {
    setCategoryModal((current) => ({ ...current, open: false }));
  }

  async function handleSubmitCategory(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setSubmittingCategory(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      if (categoryModal.mode === "create") {
        const selectedParent = categoryModal.parentCode
          ? flattenedCategories.find((category) => category.code === categoryModal.parentCode)
          : null;

        if (selectedParent && selectedParent.depth >= maxCategoryDepth - 1) {
          setErrorMessage(`知识分类最多支持 ${maxCategoryDepth} 层。`);
          return;
        }

        await createKnowledgeCategory({
          appId,
          name: categoryModal.name,
          description: categoryModal.description,
          parentCode: categoryModal.parentCode || undefined,
        });
        setSuccessMessage("知识分类已创建。")
      } else if (categoryModal.categoryId) {
        await updateKnowledgeCategory(categoryModal.categoryId, {
          appId,
          name: categoryModal.name,
          description: categoryModal.description,
        });
        setSuccessMessage("知识分类已更新。")
      }

      closeCategoryModal();
      await loadCategories();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "提交知识分类失败，请稍后重试。"));
    } finally {
      setSubmittingCategory(false);
    }
  }

  async function handleDeleteCategory(category: KnowledgeCategoryTreeDto) {
    const confirmed = window.confirm(`确认删除分类“${category.name}”吗？若其下仍有知识将无法删除。`);
    if (!confirmed) {
      return;
    }

    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await deleteKnowledgeCategory(category.id, appId);
      if (selectedCategoryCode === category.code) {
        setSelectedCategoryCode(null);
      }
      await loadCategories();
      setSuccessMessage("知识分类已删除。")
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "删除知识分类失败，请稍后重试。"));
    }
  }

  function renderCategoryNodes(nodes: KnowledgeCategoryTreeDto[]) {
    return nodes.map((category) => {
      const active = selectedCategoryCode === category.code;
      const hasChildren = category.children.length > 0;
      const allowCreateChild = canCreateChildCategory(category);

      return (
        <div key={category.id}>
          <div className="relative">
            <div
              className={[
                "group flex items-start gap-2 rounded-sm px-3 py-2 transition-colors",
                active ? "bg-canvas-subtle" : "hover:bg-canvas-subtle",
              ].join(" ")}
            >
              <span className="mt-[2px] inline-flex h-5 w-5 items-center justify-center text-[12px] text-fg-muted">
                {hasChildren ? "-" : "-"}
              </span>
              <button
                className="min-w-0 flex-1 text-left"
                onClick={() => {
                  setSelectedCategoryCode(category.code);
                }}
                type="button"
              >
                <span className="block text-[13px] font-semibold text-fg-default">{category.name}</span>
                <span className="mt-1 block text-[12px] leading-5 text-fg-muted">{category.description || "暂无分类说明"}</span>
              </button>
              <div className="flex shrink-0 flex-wrap gap-1 opacity-0 transition-opacity group-hover:opacity-100 group-focus-within:opacity-100">
                {allowCreateChild ? (
                  <Button className="px-2" onClick={() => openCreateCategory(category.code)} variant="ghost">
                    新增子分类
                  </Button>
                ) : null}
                <Button className="px-2" onClick={() => openEditCategory(category)} variant="ghost">
                  编辑
                </Button>
                <Button className="px-2" onClick={() => void handleDeleteCategory(category)} variant="ghost">
                  删除
                </Button>
              </div>
            </div>
          </div>
          {hasChildren ? (
            <div className="ml-3 border-l border-border-muted pl-3">
              <div className="space-y-1">{renderCategoryNodes(category.children)}</div>
            </div>
          ) : null}
        </div>
      );
    });
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title={`${application.name} · 目录管理`}
        description="维护知识分类树，供知识列表页按目录筛选和归档。"
        actions={
          <>
            <Button onClick={() => void loadCategories()} variant="secondary">
              刷新数据
            </Button>
          </>
        }
      />
      {errorMessage ? (
        <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}
      {successMessage ? (
        <div className="rounded-sm border border-[rgba(26,127,55,0.24)] bg-[rgba(26,127,55,0.08)] px-3 py-2 text-[12px] leading-5 text-success">
          {successMessage}
        </div>
      ) : null}
      <section>
        <SectionCard
          description="支持新增根分类、子分类，以及编辑和删除空分类。"
          title="知识分类树"
          actions={
            <Button onClick={() => openCreateCategory("")} variant="ghost">
              新增根分类
            </Button>
          }
        >
          <div className="space-y-3 px-4 py-4">
            {categoriesLoading ? (
              <SkeletonListRows rows={5} />
            ) : categories.length === 0 ? (
              <div className="rounded-sm border border-dashed border-border-default px-3 py-6 text-[13px] text-fg-muted">
                当前还没有知识分类，请先创建分类。
              </div>
            ) : (
              <div className="space-y-1 border-l border-border-muted pl-3">{renderCategoryNodes(categories)}</div>
            )}
          </div>
        </SectionCard>
      </section>
      {categoryModal.open ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="w-full max-w-lg rounded-sm border border-border-default bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-4 py-3">
              <div>
                <h2 className="text-[16px] font-semibold text-fg-default">
                  {categoryModal.mode === "create" ? "新增知识分类" : "编辑知识分类"}
                </h2>
                <p className="mt-1 text-[12px] text-fg-muted">知识条目按分类归档管理。</p>
              </div>
              <Button onClick={closeCategoryModal} variant="ghost">
                关闭
              </Button>
            </div>
            <form className="space-y-4 px-4 py-4" onSubmit={handleSubmitCategory}>
              {categoryModal.mode === "create" ? (
                <div>
                  <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="knowledge-category-parent">
                    父级分类
                  </label>
                  <select
                    className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                    id="knowledge-category-parent"
                    onChange={(event) => setCategoryModal((current) => ({ ...current, parentCode: event.target.value }))}
                    value={categoryModal.parentCode}
                  >
                    <option value="">无，创建为根分类</option>
                    {creatableParentCategories.map((category) => (
                      <option key={category.id} value={category.code}>
                        {`${"-".repeat(category.depth)} ${category.name}`.trim()}
                      </option>
                    ))}
                  </select>
                  <p className="mt-2 text-[12px] text-fg-muted">知识分类最多支持 5 层。</p>
                </div>
              ) : null}
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="knowledge-category-name">
                  分类名称
                </label>
                <input
                  className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="knowledge-category-name"
                  onChange={(event) => setCategoryModal((current) => ({ ...current, name: event.target.value }))}
                  required
                  value={categoryModal.name}
                />
              </div>
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default" htmlFor="knowledge-category-description">
                  分类说明
                </label>
                <textarea
                  className="min-h-24 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[14px] outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  id="knowledge-category-description"
                  onChange={(event) => setCategoryModal((current) => ({ ...current, description: event.target.value }))}
                  value={categoryModal.description}
                />
              </div>
              <div className="flex justify-end gap-2">
                <Button onClick={closeCategoryModal} variant="ghost">
                  取消
                </Button>
                <Button disabled={submittingCategory} type="submit" variant="primary">
                  {submittingCategory ? "提交中..." : categoryModal.mode === "create" ? "创建分类" : "保存分类"}
                </Button>
              </div>
            </form>
          </div>
        </div>
      ) : null}
    </div>
  );
}
