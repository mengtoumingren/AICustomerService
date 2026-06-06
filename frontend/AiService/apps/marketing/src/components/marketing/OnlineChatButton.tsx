import { useState } from "react";

import { ChatDialog } from "./ChatDialog";

export function OnlineChatButton() {
  const [dialogOpen, setDialogOpen] = useState(false);

  return (
    <>
      <button
        className="fixed bottom-6 right-6 z-40 flex items-center gap-2.5 rounded-full bg-[#0969da] px-5 py-3 text-[14px] font-semibold text-white shadow-lg transition hover:bg-[#0550ae] hover:shadow-xl active:scale-95"
        onClick={() => setDialogOpen(true)}
        type="button"
      >
        {/* Chat bubble icon */}
        <svg className="h-5 w-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path
            d="M8 12h.01M12 12h.01M16 12h.01M21 12c0 4.418-4.03 8-9 8a9.863 9.863 0 01-4.255-.949L3 20l1.395-3.72C3.512 15.042 3 13.574 3 12c0-4.418 4.03-8 9-8s9 3.582 9 8z"
            strokeLinecap="round"
            strokeLinejoin="round"
            strokeWidth={2}
          />
        </svg>
        在线咨询
      </button>
      <ChatDialog onClose={() => setDialogOpen(false)} open={dialogOpen} />
    </>
  );
}
