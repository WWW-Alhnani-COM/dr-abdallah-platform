import Image from "next/image";

const markSources = {
  light: "/ae-mark-light.svg",
  dark: "/ae-mark-dark.svg",
  mono: "/ae-mark-mono.svg",
  default: "/ae-mark.svg",
} as const;

type AeBrandMarkProps = {
  variant?: keyof typeof markSources;
  className?: string;
  decorative?: boolean;
};

export function AeBrandMark({
  variant = "default",
  className,
  decorative = false,
}: AeBrandMarkProps) {
  return (
    <Image
      src={markSources[variant]}
      alt={decorative ? "" : "شعار منصة د. عبدالله لتعليم اللغة الإنجليزية"}
      aria-hidden={decorative || undefined}
      width={120}
      height={120}
      className={className}
      unoptimized
    />
  );
}
