import { useCallback, useEffect, useRef, useState } from "react";

import { CHAT_CONFIG } from "../../config/chat-config";
import { getOrCreateChatUser } from "../../utils/chat-user";

type DialogStatus = "loading" | "ready" | "error";

interface ChatDialogProps {
  open: boolean;
  onClose: () => void;
}

export function ChatDialog({ open, onClose }: ChatDialogProps) {
  const iframeRef = useRef<HTMLIFrameElement>(null);
  const [status, setStatus] = useState<DialogStatus>("loading");
  const [iframeLoaded, setIframeLoaded] = useState(false);
  const [errorMessage, setErrorMessage] = useState("");
  const [retryCounter, setRetryCounter] = useState(0);

  const launchChat = useCallback(async () => {
    setStatus("loading");
    setErrorMessage("");

    const user = getOrCreateChatUser();

    try {
      const response = await fetch("/portal-api/api/launch", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          account: user.account,
          userName: user.name,
          appId: CHAT_CONFIG.appId,
        }),
      });

      if (!response.ok) {
        throw new Error(`认证请求失败 (${response.status})`);
      }

      const data = (await response.json()) as { redirectUrl: string };

      if (iframeRef.current) {
        iframeRef.current.src = data.redirectUrl;
      }
      setStatus("ready");
    } catch (error) {
      setErrorMessage(
        error instanceof Error ? error.message : "无法连接客服服务，请稍后重试。",
      );
      setStatus("error");
    }
  }, []);

  useEffect(() => {
    if (!open) {
      if (iframeRef.current) {
        iframeRef.current.src = "about:blank";
      }
      setStatus("loading");
      setIframeLoaded(false);
      setErrorMessage("");
      return;
    }

    let cancelled = false;

    setIframeLoaded(false);

    void launchChat().then(() => {
      // ensure component is still mounted
      void Promise.resolve(cancelled);
    });

    return () => {
      cancelled = true;
    };
    // retryCounter is used to re-trigger the effect on retry
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, retryCounter]);

  const handleRetry = () => {
    setRetryCounter((c) => c + 1);
  };

  if (!open) {
    return null;
  }

  return (
    <div className="fixed inset-0 z-50 flex flex-col bg-white md:bottom-24 md:left-auto md:right-6 md:top-auto md:h-[600px] md:w-[680px] md:rounded-xl md:shadow-2xl">

        {/* Close button — inside on mobile, above on desktop */}
        <div className="absolute right-2 top-2 z-20 md:right-1 md:-top-9">
          <button
            className="flex h-7 w-7 items-center justify-center rounded-full bg-black/40 text-white/90 backdrop-blur-sm transition hover:bg-black/60 md:h-6 md:w-6"
            onClick={onClose}
            type="button"
          >
            <svg className="h-4 w-4 md:h-3.5 md:w-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path
                d="M18 6L6 18M6 6l12 12"
                strokeLinecap="round"
                strokeLinejoin="round"
                strokeWidth={2}
              />
            </svg>
          </button>
        </div>

        {/* Content */}
        <div className="relative flex-1 overflow-hidden md:rounded-xl">
          {/* Loading overlay — shows during API call AND while iframe loads */}
          {status !== "error" && !iframeLoaded ? (
            <div className="absolute inset-0 z-10 flex items-center justify-center bg-white">
              <div className="text-center">
                {/* Animated chat bubble */}
                <div className="relative mx-auto flex h-16 w-16 items-center justify-center">
                  <div className="absolute inset-0 animate-ping rounded-2xl bg-[#3b82f6]/20" />
                  <div className="absolute inset-2 animate-pulse rounded-xl bg-[#3b82f6]/30" />
                  <svg
                    className="relative h-8 w-8 text-[#3b82f6]"
                    fill="none"
                    stroke="currentColor"
                    viewBox="0 0 24 24"
                  >
                    <path
                      d="M8 12h.01M12 12h.01M16 12h.01M21 12c0 4.418-4.03 8-9 8a9.863 9.863 0 01-4.255-.949L3 20l1.395-3.72C3.512 15.042 3 13.574 3 12c0-4.418 4.03-8 9-8s9 3.582 9 8z"
                      strokeLinecap="round"
                      strokeLinejoin="round"
                      strokeWidth={1.5}
                    />
                  </svg>
                </div>
                {/* Text */}
                <div className="mt-6 space-y-2">
                  <p className="text-[15px] font-medium text-[#1f2328]">正在连接客服</p>
                  <div className="flex items-center justify-center gap-1">
                    <span className="h-1.5 w-1.5 animate-bounce rounded-full bg-[#3b82f6]" style={{ animationDelay: "0ms" }} />
                    <span className="h-1.5 w-1.5 animate-bounce rounded-full bg-[#3b82f6]" style={{ animationDelay: "150ms" }} />
                    <span className="h-1.5 w-1.5 animate-bounce rounded-full bg-[#3b82f6]" style={{ animationDelay: "300ms" }} />
                  </div>
                </div>
              </div>
            </div>
          ) : null}

          {/* Error state */}
          {status === "error" ? (
            <div className="absolute inset-0 flex items-center justify-center">
              <div className="max-w-sm text-center">
                <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-full bg-[#fef2f2] text-[#dc2626]">
                  <svg className="h-6 w-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path
                      d="M12 9v2m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z"
                      strokeLinecap="round"
                      strokeLinejoin="round"
                      strokeWidth={2}
                    />
                  </svg>
                </div>
                <p className="mt-4 text-[15px] font-medium text-[#1f2328]">连接失败</p>
                <p className="mt-2 text-[13px] leading-6 text-[#656d76]">{errorMessage}</p>
                <button
                  className="mt-4 inline-flex h-9 items-center rounded-lg bg-[#0969da] px-4 text-[13px] font-semibold text-white transition hover:bg-[#0550ae]"
                  onClick={handleRetry}
                  type="button"
                >
                  重试
                </button>
              </div>
            </div>
          ) : null}

          {/* Iframe */}
          <iframe
            ref={iframeRef}
            className={`h-full w-full border-none transition-opacity duration-300 ${iframeLoaded ? "opacity-100" : "opacity-0"}`}
            name="chat-frame"
            title="在线客服"
            onLoad={() => setIframeLoaded(true)}
          />
        </div>
    </div>
  );
}
