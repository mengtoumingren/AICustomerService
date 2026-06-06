import { useEffect } from "react";

interface SeoHeadProps {
  title: string;
  description?: string;
  image?: string;
  url?: string;
}

const BASE_URL = "https://aiservice.example.com";

export function SeoHead({ title, description, image, url }: SeoHeadProps) {
  const fullTitle = title.includes("通用智能客服") ? title : `${title} - 通用智能客服`;

  useEffect(() => {
    document.title = fullTitle;

    setMeta("description", description ?? "");
    setMeta("og:title", fullTitle);
    setMeta("og:description", description ?? "");
    setMeta("og:url", url ? `${BASE_URL}${url}` : BASE_URL);
    setMeta("twitter:title", fullTitle);
    setMeta("twitter:description", description ?? "");
    setMeta("weixin:title", fullTitle);
    setMeta("weixin:description", description ?? "");

    if (image) {
      setMeta("og:image", `${BASE_URL}${image}`);
      setMeta("twitter:image", `${BASE_URL}${image}`);
      setMeta("weixin:image", `${BASE_URL}${image}`);
    }
  }, [fullTitle, description, image, url]);

  return null;
}

function setMeta(property: string, content: string) {
  if (!content) return;

  // Try property first (OG), then name fallback
  let el = document.querySelector(`meta[property="${property}"]`)
    ?? document.querySelector(`meta[name="${property}"]`);

  if (el) {
    el.setAttribute("content", content);
    return;
  }

  // Create new meta tag
  el = document.createElement("meta");
  if (property.startsWith("og:") || property.startsWith("twitter:")) {
    el.setAttribute("property", property);
  } else {
    el.setAttribute("name", property);
  }
  el.setAttribute("content", content);
  document.head.appendChild(el);
}
