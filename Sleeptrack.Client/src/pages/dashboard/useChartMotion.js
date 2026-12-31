// Animation des graphiques.
import { useEffect, useRef } from "react";

export default function useChartMotion(dataKey) {
  const ref = useRef(null);
  const previousBars = useRef(new Map());

  useEffect(() => {
    const svg = ref.current;
    if (!svg || !svg.animate) return;
    const reduced = window.matchMedia?.("(prefers-reduced-motion: reduce)");
    const animations = [];
    let played = false;
    const bars = [...svg.querySelectorAll("[data-chart-bar]")].map(
      (element) => {
        const next = {
          y: Number(element.getAttribute("y")),
          height: Number(element.getAttribute("height")),
        };
        const previous = previousBars.current.get(element.dataset.chartBar) ?? {
          y: next.y + next.height,
          height: 0,
        };
        return { element, next, previous };
      },
    );
    previousBars.current = new Map(
      bars.map((bar) => [bar.element.dataset.chartBar, bar.next]),
    );

    function stop() {
      animations.forEach((animation) => animation.cancel());
    }
    function play() {
      if (played || document.hidden || reduced?.matches) return;
      played = true;
      svg.querySelectorAll("[data-chart-line]").forEach((line) => {
        animations.push(
          line.animate(
            [
              { strokeDasharray: "1 1", strokeDashoffset: 1 },
              { strokeDasharray: "1 1", strokeDashoffset: 0 },
            ],
            { duration: 1000, easing: "cubic-bezier(.22,.72,.18,1)" },
          ),
        );
      });
      bars.forEach(({ element, next, previous }, index) => {
        animations.push(
          element.animate(
            [
              { y: `${previous.y}px`, height: `${previous.height}px` },
              { y: `${next.y}px`, height: `${next.height}px` },
            ],
            {
              duration: 650,
              delay: Math.min(index * 20, 200),
              easing: "cubic-bezier(.22,.72,.18,1)",
              fill: "backwards",
            },
          ),
        );
      });
    }

    const observer =
      typeof IntersectionObserver === "undefined"
        ? null
        : new IntersectionObserver(
            (entries) => {
              if (entries[0].isIntersecting) {
                play();
                if (played) observer.disconnect();
              }
            },
            { threshold: 0.2 },
          );
    if (observer) observer.observe(svg);
    else play();
    reduced?.addEventListener("change", stop);
    document.addEventListener("visibilitychange", stop);
    return () => {
      observer?.disconnect();
      stop();
      reduced?.removeEventListener("change", stop);
      document.removeEventListener("visibilitychange", stop);
    };
  }, [dataKey]);
  return ref;
}
