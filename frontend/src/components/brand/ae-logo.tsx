import { useId, type SVGProps } from "react";

type LogoProps = SVGProps<SVGSVGElement> & {
  variant?: "mark" | "horizontal";
  inverse?: boolean;
};

export function AeLogo({
  variant = "mark",
  inverse = false,
  ...props
}: LogoProps) {
  const gradientId = `ae-sky-${useId().replace(/:/g, "")}`;
  const ink = inverse ? "#FFFFFF" : "#0B2239";

  return (
    <svg
      viewBox={variant === "mark" ? "0 0 120 120" : "0 0 360 92"}
      role="img"
      aria-label="Dr. Abdallah English"
      xmlns="http://www.w3.org/2000/svg"
      focusable="false"
      preserveAspectRatio="xMidYMid meet"
      {...props}
    >
      <defs>
        <linearGradient id={gradientId} x1="0" y1="0" x2="1" y2="1">
          <stop stopColor="#62C6F2" />
          <stop offset="1" stopColor="#00A8E8" />
        </linearGradient>
      </defs>
      {variant === "mark" ? (
        <>
          <circle
            cx="60"
            cy="60"
            r="55"
            fill={inverse ? "#17364D" : "#E6F6FD"}
            stroke="#BDEBFA"
            strokeWidth="2"
          />
          <path
            d="M27 83 52 28h12l25 55H75l-5-12H46l-5 12H27Zm24-23h15L58.5 42 51 60Z"
            fill={`url(#${gradientId})`}
          />
          <path
            d="M57 73h31v10H52l5-10Zm8-18h23v9H65v-9Zm-3-18h26v9H62v-9Z"
            fill={ink}
          />
        </>
      ) : (
        <>
          <circle
            cx="46"
            cy="46"
            r="42"
            fill={inverse ? "#17364D" : "#E6F6FD"}
            stroke="#BDEBFA"
            strokeWidth="2"
          />
          <path
            d="M21 70 40 22h10l20 48H57l-4-10H36l-4 10H21Zm19-20h10l-5-13-5 13Z"
            fill={`url(#${gradientId})`}
          />
          <path
            d="M45 61h25v9H41l4-9Zm6-16h19v8H51v-8Zm-2-16h21v8H49v-8Z"
            fill={ink}
          />
          <text
            x="101"
            y="42"
            fill={ink}
            fontFamily="Inter, Arial, sans-serif"
            fontSize="25"
            fontWeight="800"
            letterSpacing="-1.1"
          >
            DR. ABDALLAH
          </text>
          <text
            x="103"
            y="65"
            fill="#00A8E8"
            fontFamily="Inter, Arial, sans-serif"
            fontSize="10.5"
            fontWeight="700"
            letterSpacing="2.7"
          >
            ENGLISH LEARNING PLATFORM
          </text>
        </>
      )}
    </svg>
  );
}
