// Tests des graphiques.
import { act, cleanup, render } from "@testing-library/react";
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { DurationChart, ScoreChart } from "./Charts.jsx";

vi.mock("../../i18n/TextsContext.jsx", () => ({
  useTexts: () => ({
    language: "fr",
    t: (key, ...args) => [key, ...args].join("|"),
  }),
}));

let observers;
let animations;
let reduced;
beforeEach(() => {
  observers = [];
  animations = [];
  reduced = false;
  vi.stubGlobal("matchMedia", () => ({
    matches: reduced,
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
  }));
  vi.stubGlobal(
    "IntersectionObserver",
    class {
      constructor(callback) {
        this.callback = callback;
        this.disconnect = vi.fn();
        observers.push(this);
      }
      observe() {}
    },
  );
  Element.prototype.animate = vi.fn(function (frames, options) {
    const animation = { cancel: vi.fn(), frames, options, element: this };
    animations.push(animation);
    return animation;
  });
});
afterEach(() => {
  cleanup();
  delete Element.prototype.animate;
  vi.unstubAllGlobals();
});
const reveal = () =>
  act(() => observers.at(-1).callback([{ isIntersecting: true }]));

it("dessine la courbe à son apparition et conserve les vrais scores accessibles", () => {
  const { container } = render(
    <ScoreChart nights={[{ date: "2026-11-29", totalScore: 82 }]} />,
  );
  const svg = container.querySelector("svg");
  expect(svg).toHaveAccessibleName("Dashboard_Chart_ScoreAria|82|82|82");
  expect(animations).toHaveLength(0);
  reveal();
  expect(animations).toHaveLength(1);
  expect(animations[0].element.tagName.toLowerCase()).toBe("polyline");
  expect(container.querySelector('text[font-weight="700"]')).toHaveTextContent(
    "82",
  );
});

it("fait évoluer une barre depuis sa hauteur précédente lors du changement de période", () => {
  const { container, rerender, unmount } = render(
    <DurationChart goal={8} nights={[{ date: "2026-11-29", sleepHours: 8 }]} />,
  );
  reveal();
  const oldHeight = container
    .querySelector("[data-chart-bar]")
    .getAttribute("height");
  rerender(
    <DurationChart goal={8} nights={[{ date: "2026-11-29", sleepHours: 6 }]} />,
  );
  const newHeight = container
    .querySelector("[data-chart-bar]")
    .getAttribute("height");
  reveal();
  const frames = animations.at(-1).frames;
  expect(frames[0].height).toBe(`${Number(oldHeight)}px`);
  expect(frames[1].height).toBe(`${Number(newHeight)}px`);
  expect(oldHeight).not.toBe(newHeight);
  unmount();
  expect(
    animations.every((animation) => animation.cancel.mock.calls.length > 0),
  ).toBe(true);
});

it("affiche les graphiques complets sans mouvement quand les animations sont réduites", () => {
  reduced = true;
  const { container } = render(
    <DurationChart goal={8} nights={[{ date: "2026-11-29", sleepHours: 7 }]} />,
  );
  reveal();
  expect(animations).toHaveLength(0);
  expect(
    Number(container.querySelector("[data-chart-bar]").getAttribute("height")),
  ).toBeGreaterThan(0);
});
