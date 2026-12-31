// Tests du cerveau de l'accueil.
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import initializeBrain from "./brain.js";

let root;
let context;

beforeEach(() => {
  vi.useFakeTimers();
  sessionStorage.clear();
  context = new Proxy(
    {},
    {
      get: (object, key) =>
        object[key] ?? (object[key] = vi.fn(() => ({ addColorStop: vi.fn() }))),
    },
  );
  vi.spyOn(HTMLCanvasElement.prototype, "getContext").mockReturnValue(context);
  vi.stubGlobal("matchMedia", () => ({
    matches: true,
    addEventListener: vi.fn(),
  }));
  vi.stubGlobal(
    "requestAnimationFrame",
    vi.fn(() => 1),
  );
  vi.stubGlobal("cancelAnimationFrame", vi.fn());
  vi.stubGlobal(
    "ResizeObserver",
    class {
      observe() {}
      disconnect() {}
    },
  );
  vi.stubGlobal(
    "IntersectionObserver",
    class {
      observe() {}
      disconnect() {}
    },
  );
  vi.stubGlobal(
    "fetch",
    vi
      .fn()
      .mockResolvedValue({
        ok: true,
        json: async () => [[0, 0, 0, 150, 100, 200]],
      }),
  );
  root = document.createElement("div");
  root.innerHTML = `<a data-jump="habits" href="#habitudes">Habitudes</a>
    <div class="sb-stage"><canvas data-brain-src="/data/home/brain.json"></canvas></div>
    ${Array.from({ length: 6 }, (_, index) => `<button class="sb-bubble" data-detail="Explication ${index}"><span>Habitude ${index}</span></button>`).join("")}
    <section class="sb-detail" hidden><button class="sb-close">Fermer</button><h2></h2><p></p><a>Source</a></section>`;
  root.querySelector(".sb-stage").getBoundingClientRect = () => ({
    width: 1000,
    height: 500,
  });
  document.body.append(root);
});

afterEach(() => {
  root.remove();
  vi.useRealTimers();
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

it("reprend le rendu lumineux de dev et masque le chargement lorsque les points sont prêts", async () => {
  const cleanup = initializeBrain(root);
  await vi.waitFor(() => expect(root).toHaveClass("home-brain-ready"));
  expect(context.drawImage).toHaveBeenCalled();
  cleanup();
});

it("affiche l’explication de la bulle puis la ferme automatiquement après quatre secondes", () => {
  const cleanup = initializeBrain(root);
  const button = root.querySelector(".sb-bubble");
  button.click();
  expect(root.querySelector(".sb-detail")).not.toHaveAttribute("hidden");
  expect(root.querySelector(".sb-detail p")).toHaveTextContent("Explication 0");
  vi.advanceTimersByTime(3999);
  expect(button).toHaveAttribute("aria-expanded", "true");
  vi.advanceTimersByTime(1);
  expect(root.querySelector(".sb-detail")).toHaveAttribute("hidden");
  expect(button).toHaveAttribute("aria-expanded", "false");
  cleanup();
});

it("retire les écouteurs au départ de la page pour éviter les réactions en double au retour", () => {
  const cleanup = initializeBrain(root);
  cleanup();
  root.querySelector(".sb-bubble").click();
  expect(root.querySelector(".sb-detail")).toHaveAttribute("hidden");
  expect(vi.getTimerCount()).toBe(0);
});
