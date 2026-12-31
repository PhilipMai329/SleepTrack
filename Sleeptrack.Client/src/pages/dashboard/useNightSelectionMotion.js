// Animation du choix d'une nuit.
import { useEffect, useRef } from "react";

export default function useNightSelectionMotion(selectedScore) {
  const ref = useRef(null);
  const origin = useRef(null);

  useEffect(() => {
    const start = origin.current;
    if (!start || selectedScore?.date !== start.date) return;
    origin.current = null;
    if (
      window.matchMedia?.("(prefers-reduced-motion: reduce)").matches ||
      !ref.current?.animate
    )
      return;
    const ring = ref.current.querySelector(".score-ring");
    if (!ring) return;
    const bounds = ring.getBoundingClientRect();
    const x = bounds.left + bounds.width / 2;
    const y = bounds.top + bounds.height / 2;
    const light = document.createElement("span");
    light.className = "night-selection-light";
    light.setAttribute("aria-hidden", "true");
    document.body.append(light);
    const flight = light.animate(
      [
        {
          transform: `translate(${start.x}px, ${start.y}px) scale(.4)`,
          opacity: 0,
        },
        {
          transform: `translate(${(start.x + x) / 2}px, ${Math.min(start.y, y) - 45}px) scale(1.4)`,
          opacity: 0.9,
          offset: 0.5,
        },
        { transform: `translate(${x}px, ${y}px) scale(.3)`, opacity: 0 },
      ],
      { duration: 750, easing: "cubic-bezier(.22,.72,.18,1)" },
    );
    const pulse = ring.animate(
      [
        { boxShadow: "0 0 0 0px #b69ad180" },
        { boxShadow: "0 0 0 24px #b69ad100" },
      ],
      { duration: 700, delay: 450, easing: "ease-out" },
    );
    const companion = ref.current.querySelector(".mascot-panel .mascot");
    const arrival = companion?.animate(
      [
        { opacity: 0.5, transform: "translateY(5px) scale(.94)" },
        { opacity: 1, transform: "translateY(0) scale(1)" },
      ],
      { duration: 600, delay: 450, fill: "backwards", easing: "ease-out" },
    );
    flight.finished.then(
      () => light.remove(),
      () => light.remove(),
    );
    function stop() {
      flight.cancel();
      pulse.cancel();
      arrival?.cancel();
      light.remove();
    }
    const reduced = window.matchMedia?.("(prefers-reduced-motion: reduce)");
    reduced?.addEventListener("change", stop);
    return () => {
      stop();
      reduced?.removeEventListener("change", stop);
    };
  }, [selectedScore]);

  return {
    ref,
    remember(button, date) {
      const bounds = button.getBoundingClientRect();
      origin.current = {
        date,
        x: bounds.left + bounds.width / 2,
        y: bounds.top + bounds.height / 2,
      };
    },
  };
}
