import { Outlet } from "react-router-dom";

import { Card } from "@aiservice/ui";

export function ClientLayout() {
  return (
    <div className="flex h-screen flex-col overflow-hidden bg-canvas-subtle text-fg-default">
      <main className="mx-auto flex w-full max-w-[1200px] min-w-0 min-h-0 flex-1 px-0 py-0">
        <Card className="flex min-h-0 w-full min-w-0 flex-1 overflow-hidden">
          <Outlet />
        </Card>
      </main>
    </div>
  );
}