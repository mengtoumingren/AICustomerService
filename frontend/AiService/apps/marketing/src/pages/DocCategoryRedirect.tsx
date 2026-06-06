import { Navigate, useParams } from "react-router-dom";

import { getFirstPage, getDocCategory } from "../data/docs-registry";

export function DocCategoryRedirect() {
  const { category } = useParams<{ category: string }>();

  if (!category || !getDocCategory(category)) {
    return <Navigate to="/" replace />;
  }

  const first = getFirstPage(category);
  if (first) {
    return (
      <Navigate
        to={`/docs/${category}/${first.section}/${first.page}`}
        replace
      />
    );
  }

  return <Navigate to="/" replace />;
}
