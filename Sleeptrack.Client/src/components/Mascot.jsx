// Mascotte.
import { useEffect, useRef } from "react";
import { useTexts } from "../i18n/TextsContext.jsx";

const STATES = {
  radieuse: { eyes: "big", mouth: "grin", hat: 0 },
  forme: { eyes: "open", mouth: "smile", hat: 4 },
  correcte: { eyes: "open", mouth: "neutral", bags: true, hat: 12 },
  fatiguee: { eyes: "heavy", mouth: "yawn", bags: true, hat: 18 },
  epuisee: { eyes: "closed", mouth: "sad", bags: true, zzz: true, hat: 28 },
  accueil: { eyes: "big", mouth: "smile", hat: -6 },
};

const INK = "#2B2F3A";
const FUR = "#C9CEDB";

export default function Mascot({ mascot, size = 112 }) {
  const { t } = useTexts();
  const drawing = useRef(null);
  const hat = useRef(null);
  const hatAnimation = useRef(null);
  const state = STATES[mascot.id] ?? STATES.accueil;
  const label = t(
    "Mascot_AriaLabel",
    mascot.label,
    t(`Mascot_${mascot.key}_Description`),
  );

  useEffect(() => {
    const svg = drawing.current;
    let inView = true;
    function update() {
      svg.dataset.motion = inView && !document.hidden ? "on" : "off";
    }
    const observer =
      typeof IntersectionObserver === "undefined"
        ? null
        : new IntersectionObserver((entries) => {
            inView = entries[0].isIntersecting;
            update();
          });
    observer?.observe(svg);
    document.addEventListener("visibilitychange", update);
    update();
    return () => {
      observer?.disconnect();
      document.removeEventListener("visibilitychange", update);
      hatAnimation.current?.cancel();
    };
  }, []);

  function greet(event) {
    if (
      event.pointerType !== "mouse" ||
      window.matchMedia?.("(prefers-reduced-motion: reduce)").matches ||
      !hat.current.animate
    )
      return;
    hatAnimation.current?.cancel();
    hatAnimation.current = hat.current.animate(
      [
        { transform: "rotate(0deg)" },
        { transform: "rotate(-8deg)", offset: 0.4 },
        { transform: "rotate(3deg)", offset: 0.75 },
        { transform: "rotate(0deg)" },
      ],
      { duration: 750, easing: "ease-in-out" },
    );
  }

  return (
    <svg
      ref={drawing}
      width={size}
      height={size}
      viewBox="0 0 200 200"
      role="img"
      aria-label={label}
      className="mascot"
      data-state={mascot.id}
      data-eyes={state.eyes}
      onPointerEnter={greet}
    >
      <g className="mascot-tail">
        <path
          d="M146 172 Q186 168 180 128"
          fill="none"
          stroke={INK}
          strokeWidth="15"
          strokeLinecap="round"
        />
        <path
          d="M146 172 Q186 168 180 128"
          fill="none"
          stroke={FUR}
          strokeWidth="9"
          strokeLinecap="round"
        />
      </g>
      <ellipse
        cx="100"
        cy="164"
        rx="50"
        ry="34"
        fill={FUR}
        stroke={INK}
        strokeWidth="3"
      />
      <ellipse
        cx="80"
        cy="192"
        rx="14"
        ry="8"
        fill={FUR}
        stroke={INK}
        strokeWidth="3"
      />
      <ellipse
        cx="120"
        cy="192"
        rx="14"
        ry="8"
        fill={FUR}
        stroke={INK}
        strokeWidth="3"
      />
      <polygon
        points="48,96 44,54 78,74"
        fill={FUR}
        stroke={INK}
        strokeWidth="3"
        strokeLinejoin="round"
      />
      <polygon
        points="152,96 156,54 122,74"
        fill={FUR}
        stroke={INK}
        strokeWidth="3"
        strokeLinejoin="round"
      />
      <polygon points="52,88 51,64 68,76" fill="#E9B9C2" />
      <polygon points="148,88 149,64 132,76" fill="#E9B9C2" />
      <ellipse
        cx="100"
        cy="104"
        rx="56"
        ry="46"
        fill={FUR}
        stroke={INK}
        strokeWidth="3"
      />
      <circle cx="70" cy="122" r="8" fill="#F2A7B3" opacity="0.5" />
      <circle cx="130" cy="122" r="8" fill="#F2A7B3" opacity="0.5" />
      {state.bags && (
        <>
          <path
            d="M68 117 Q78 122 88 117"
            fill="none"
            stroke="#8C8FA8"
            strokeWidth="2.5"
            strokeLinecap="round"
          />
          <path
            d="M112 117 Q122 122 132 117"
            fill="none"
            stroke="#8C8FA8"
            strokeWidth="2.5"
            strokeLinecap="round"
          />
        </>
      )}
      <g className="mascot-eyes">
        {state.eyes === "big" && (
          <>
            <ellipse cx="78" cy="104" rx="9" ry="11" fill={INK} />
            <ellipse cx="122" cy="104" rx="9" ry="11" fill={INK} />
            <circle cx="81" cy="100" r="3" fill="#FFFFFF" />
            <circle cx="125" cy="100" r="3" fill="#FFFFFF" />
          </>
        )}
        {state.eyes === "open" && (
          <>
            <ellipse cx="78" cy="106" rx="7" ry="8" fill={INK} />
            <ellipse cx="122" cy="106" rx="7" ry="8" fill={INK} />
          </>
        )}
        {state.eyes === "heavy" && (
          <>
            <path
              d="M70 106 Q78 100 86 106 L86 110 Q78 113 70 110 Z"
              fill={INK}
            />
            <path
              d="M114 106 Q122 100 130 106 L130 110 Q122 113 114 110 Z"
              fill={INK}
            />
            <path
              d="M68 104 L88 104"
              stroke={INK}
              strokeWidth="3"
              strokeLinecap="round"
            />
            <path
              d="M112 104 L132 104"
              stroke={INK}
              strokeWidth="3"
              strokeLinecap="round"
            />
          </>
        )}
        {state.eyes === "closed" && (
          <>
            <path
              d="M70 106 Q78 112 86 106"
              fill="none"
              stroke={INK}
              strokeWidth="3"
              strokeLinecap="round"
            />
            <path
              d="M114 106 Q122 112 130 106"
              fill="none"
              stroke={INK}
              strokeWidth="3"
              strokeLinecap="round"
            />
          </>
        )}
      </g>
      <polygon points="95,114 105,114 100,120" fill="#E58F9B" />
      {state.mouth === "grin" && (
        <>
          <path
            d="M84 126 Q100 146 116 126 Z"
            fill={INK}
            stroke={INK}
            strokeWidth="3"
            strokeLinejoin="round"
          />
          <path d="M92 134 Q100 140 108 134" fill="#E58F9B" />
        </>
      )}
      {state.mouth === "smile" && (
        <path
          d="M88 128 Q100 138 112 128"
          fill="none"
          stroke={INK}
          strokeWidth="3"
          strokeLinecap="round"
        />
      )}
      {state.mouth === "neutral" && (
        <path
          d="M90 130 L110 130"
          fill="none"
          stroke={INK}
          strokeWidth="3"
          strokeLinecap="round"
        />
      )}
      {state.mouth === "yawn" && (
        <ellipse cx="100" cy="132" rx="8" ry="10" fill={INK} />
      )}
      {state.mouth === "sad" && (
        <path
          d="M89 134 Q100 126 111 134"
          fill="none"
          stroke={INK}
          strokeWidth="3"
          strokeLinecap="round"
        />
      )}
      <path
        d="M52 112 L28 108"
        fill="none"
        stroke={INK}
        strokeWidth="2"
        strokeLinecap="round"
      />
      <path
        d="M52 120 L28 122"
        fill="none"
        stroke={INK}
        strokeWidth="2"
        strokeLinecap="round"
      />
      <path
        d="M148 112 L172 108"
        fill="none"
        stroke={INK}
        strokeWidth="2"
        strokeLinecap="round"
      />
      <path
        d="M148 120 L172 122"
        fill="none"
        stroke={INK}
        strokeWidth="2"
        strokeLinecap="round"
      />
      <g ref={hat} className="mascot-hat">
        <g transform={`rotate(${state.hat} 100 80)`}>
          <path
            d="M60 76 Q62 38 106 14 Q122 44 142 76 Z"
            fill="#ABA0DC"
            stroke={INK}
            strokeWidth="3"
            strokeLinejoin="round"
          />
          <circle cx="90" cy="54" r="2.5" fill="#F4F4F8" />
          <circle cx="116" cy="60" r="2.5" fill="#F4F4F8" />
          <circle cx="102" cy="38" r="2.5" fill="#F4F4F8" />
          <path
            d="M56 74 Q100 88 144 74 L146 86 Q100 100 54 86 Z"
            fill="#F4F4F8"
            stroke={INK}
            strokeWidth="3"
            strokeLinejoin="round"
          />
          <circle
            cx="106"
            cy="14"
            r="9"
            fill="#F4F4F8"
            stroke={INK}
            strokeWidth="3"
          />
        </g>
      </g>
      {state.zzz && (
        <>
          <text
            x="160"
            y="40"
            fontFamily="Inter, sans-serif"
            fontSize="22"
            fontWeight="700"
            style={{ fill: "var(--accent)" }}
          >
            z
          </text>
          <text
            x="174"
            y="22"
            fontFamily="Inter, sans-serif"
            fontSize="16"
            fontWeight="700"
            style={{ fill: "var(--accent)" }}
          >
            z
          </text>
        </>
      )}
    </svg>
  );
}
