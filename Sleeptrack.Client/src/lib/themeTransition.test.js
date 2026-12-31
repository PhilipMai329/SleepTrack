// Tests de l'animation du changement de thème.
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { changeThemeWithCircle } from "./themeTransition.js";

let button;
beforeEach(() => {
  button = document.createElement("button");
  button.getBoundingClientRect = () => ({
    left: 100,
    top: 20,
    width: 40,
    height: 40,
  });
  vi.stubGlobal("matchMedia", () => ({ matches: false }));
});
afterEach(() => {
  delete document.startViewTransition;
  delete document.documentElement.animate;
  vi.unstubAllGlobals();
});

it("change le thème immédiatement si le navigateur ne propose pas les transitions", () => {
  const apply = vi.fn();
  expect(changeThemeWithCircle(button, apply)).toBeNull();
  expect(apply).toHaveBeenCalledOnce();
});

it("respecte le choix de réduire les animations", () => {
  vi.stubGlobal("matchMedia", () => ({ matches: true }));
  document.startViewTransition = vi.fn();
  const apply = vi.fn();
  changeThemeWithCircle(button, apply);
  expect(apply).toHaveBeenCalledOnce();
  expect(document.startViewTransition).not.toHaveBeenCalled();
});

it("révèle le nouveau thème depuis le centre du bouton et permet de nettoyer l’animation", async () => {
  const animation = { cancel: vi.fn() };
  const transition = {
    ready: Promise.resolve(),
    finished: Promise.resolve(),
    skipTransition: vi.fn(),
  };
  document.startViewTransition = vi.fn((update) => {
    update();
    return transition;
  });
  document.documentElement.animate = vi.fn(() => animation);
  const apply = vi.fn();
  const motion = changeThemeWithCircle(button, apply);
  await transition.ready;
  expect(apply).toHaveBeenCalledOnce();
  expect(document.documentElement.animate).toHaveBeenCalledWith(
    {
      clipPath: [
        expect.stringContaining("at 120px 40px"),
        expect.stringContaining("at 120px 40px"),
      ],
    },
    expect.objectContaining({ pseudoElement: "::view-transition-new(root)" }),
  );
  motion.cancel();
  expect(animation.cancel).toHaveBeenCalledOnce();
  expect(transition.skipTransition).toHaveBeenCalledOnce();
});

it("ignore une capture interrompue tout en conservant le thème demandé", async () => {
  const transition = {
    ready: Promise.reject(new Error("interrompu")),
    finished: Promise.resolve(),
    skipTransition: vi.fn(),
  };
  document.startViewTransition = vi.fn((update) => {
    update();
    return transition;
  });
  document.documentElement.animate = vi.fn();
  const apply = vi.fn();
  const motion = changeThemeWithCircle(button, apply);
  await motion.finished;
  expect(apply).toHaveBeenCalledOnce();
  expect(document.documentElement.animate).not.toHaveBeenCalled();
});
