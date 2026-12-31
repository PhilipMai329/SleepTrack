// Tests de l'animation du choix d'une nuit.
import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import useNightSelectionMotion from "./useNightSelectionMotion.js";

let animations;
let reduced;
beforeEach(() => {
  animations = [];
  reduced = false;
  vi.stubGlobal("matchMedia", () => ({
    matches: reduced,
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
  }));
  Element.prototype.animate = vi.fn(() => {
    const animation = { cancel: vi.fn(), finished: new Promise(() => {}) };
    animations.push(animation);
    return animation;
  });
});
afterEach(() => {
  cleanup();
  delete Element.prototype.animate;
  vi.unstubAllGlobals();
});

function Example({ score }) {
  const motion = useNightSelectionMotion(score);
  return (
    <div ref={motion.ref}>
      <button
        onClick={(event) => motion.remember(event.currentTarget, "2026-11-29")}
      >
        Choisir
      </button>
      <div className="score-ring" />
      <div className="mascot-panel">
        <svg className="mascot" />
      </div>
    </div>
  );
}

it("attend la réponse de la nuit choisie puis retire le halo au départ de la page", () => {
  const { rerender, unmount } = render(<Example score={null} />);
  fireEvent.click(screen.getByRole("button", { name: "Choisir" }));
  expect(document.querySelector(".night-selection-light")).toBeNull();
  rerender(<Example score={{ date: "2026-11-29", totalScore: 82 }} />);
  expect(document.querySelector(".night-selection-light")).toHaveAttribute(
    "aria-hidden",
    "true",
  );
  expect(animations).toHaveLength(3);
  unmount();
  expect(document.querySelector(".night-selection-light")).toBeNull();
  expect(
    animations.every((animation) => animation.cancel.mock.calls.length === 1),
  ).toBe(true);
});

it("met à jour la sélection sans créer de halo si les animations sont réduites", () => {
  reduced = true;
  const { rerender } = render(<Example score={null} />);
  fireEvent.click(screen.getByRole("button", { name: "Choisir" }));
  rerender(<Example score={{ date: "2026-11-29", totalScore: 82 }} />);
  expect(animations).toHaveLength(0);
  expect(document.querySelector(".night-selection-light")).toBeNull();
});
