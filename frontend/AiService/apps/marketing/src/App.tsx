import { Navigate, Route, Routes } from "react-router-dom";

import { MarketingLayout } from "./layouts/MarketingLayout";
import { HomePage } from "./pages/HomePage";
import { CaseStudiesPage } from "./pages/CaseStudiesPage";
import { DocPage } from "./pages/DocPage";
import { DocCategoryRedirect } from "./pages/DocCategoryRedirect";
import { NotFoundPage } from "./pages/NotFoundPage";

export function App() {
  return (
    <Routes>
      <Route element={<MarketingLayout />}>
        <Route index element={<HomePage />} />

        <Route path="cases" element={<CaseStudiesPage />} />

        <Route path="docs">
          <Route index element={<Navigate to="/docs/user-guide/admin/overview" replace />} />

          <Route path=":category">
            <Route index element={<DocCategoryRedirect />} />
            <Route path=":section/:page" element={<DocPage />} />
          </Route>
        </Route>

        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  );
}
