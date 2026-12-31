// Curseur lumineux de l'accueil.
export default function initializeHomeCursor(root) {
  const lifecycle = new AbortController();
  function listen(target, event, handler, options = {}) {
    target.addEventListener(event, handler, {
      ...options,
      signal: lifecycle.signal,
    });
  }
  const reduced = matchMedia("(prefers-reduced-motion: reduce)");
  const cursor = root.querySelector(".sb-cursor");
  const cometCore = cursor.querySelector(".sb-comet-core");
  const cometFollower = cursor.querySelector(".sb-comet-follower");
  const cometSparks = [...cursor.querySelectorAll(".sb-comet-spark")];
  const cometWave = cursor.querySelector(".sb-comet-wave");
  const finePointer = matchMedia("(hover: hover) and (pointer: fine)");
  let cursorFrame = null,
    cursorX = 0,
    cursorY = 0,
    followerX = 0,
    followerY = 0,
    cursorLast = 0;
  const sparkPositions = cometSparks.map(() => ({
    x: 0,
    y: 0,
  }));
  const moveElement = (el, x, y, half) => {
    el.style.transform =
      "translate3d(" + (x - half) + "px," + (y - half) + "px,0)";
  };

  function cursorTick(stamp) {
    cursorFrame = null;
    if (!root.classList.contains("sb-cursor-active")) return;
    const dt = cursorLast
      ? Math.min((stamp - cursorLast) / 1000, 0.05)
      : 1 / 60;
    cursorLast = stamp;
    const ease = reduced.matches ? 1 : 1 - Math.exp(-dt * 17);
    followerX += (cursorX - followerX) * ease;
    followerY += (cursorY - followerY) * ease;
    moveElement(cometCore, cursorX, cursorY, 3.5);
    moveElement(cometFollower, followerX, followerY, 17);
    let px = cursorX,
      py = cursorY,
      moving = Math.hypot(cursorX - followerX, cursorY - followerY) > 0.08;
    sparkPositions.forEach((p, i) => {
      const follow = reduced.matches ? 1 : 1 - Math.exp(-dt * 20);
      p.x += (px - p.x) * follow;
      p.y += (py - p.y) * follow;
      const distance = Math.hypot(cursorX - p.x, cursorY - p.y);
      cometSparks[i].style.opacity = String(
        Math.min(0.65, distance / 22) * (1 - i * 0.15),
      );
      moveElement(cometSparks[i], p.x, p.y, 2);
      cometSparks[i].style.scale = String(1 - i * 0.13);
      moving ||= distance > 0.2;
      px = p.x;
      py = p.y;
    });
    if (moving) cursorFrame = requestAnimationFrame(cursorTick);
  }

  function hideCursor() {
    root.classList.remove(
      "sb-cursor-active",
      "sb-cursor-over-control",
      "sb-cursor-pressed",
    );
    if (cursorFrame !== null) cancelAnimationFrame(cursorFrame);
    cursorFrame = null;
    cursorLast = 0;
  }

  function moveCursor(e) {
    if (e.pointerType !== "mouse" || !finePointer.matches) {
      hideCursor();
      return;
    }
    const bounds = root.getBoundingClientRect();
    cursorX = e.clientX - bounds.left;
    cursorY = e.clientY - bounds.top;
    if (!root.classList.contains("sb-cursor-active")) {
      followerX = cursorX;
      followerY = cursorY;
      sparkPositions.forEach((p) => {
        p.x = cursorX;
        p.y = cursorY;
      });
      moveElement(cometCore, cursorX, cursorY, 3.5);
      moveElement(cometFollower, cursorX, cursorY, 17);
      cometSparks.forEach((s) => {
        s.style.opacity = "0";
      });
    }
    root.classList.add("sb-cursor-active");
    root.classList.toggle(
      "sb-cursor-over-control",
      !!e.target.closest("button,a,input,summary,label"),
    );
    if (cursorFrame === null) {
      cursorLast = 0;
      cursorFrame = requestAnimationFrame(cursorTick);
    }
  }
  listen(root, "pointermove", moveCursor);
  listen(root, "pointerenter", moveCursor);
  listen(root, "pointerleave", hideCursor);
  listen(root, "pointercancel", hideCursor);
  listen(root, "pointerdown", (e) => {
    moveCursor(e);
    if (e.pointerType !== "mouse" || !finePointer.matches) return;
    root.classList.add("sb-cursor-pressed");
    if (!reduced.matches) {
      moveElement(cometWave, cursorX, cursorY, 19);
      cometWave.firstElementChild.animate(
        [
          {
            opacity: 0.75,
            transform: "scale(.4)",
          },
          {
            opacity: 0,
            transform: "scale(1.8)",
          },
        ],
        {
          duration: 420,
          easing: "ease-out",
        },
      );
    }
  });
  listen(window, "pointerup", () => root.classList.remove("sb-cursor-pressed"));
  listen(window, "blur", hideCursor);
  listen(window, "scroll", hideCursor, {
    passive: true,
  });
  listen(document, "visibilitychange", () => {
    if (document.hidden) hideCursor();
  });
  listen(finePointer, "change", hideCursor);

  return () => {
    lifecycle.abort();
    hideCursor();
    cursor
      .querySelectorAll("*")
      .forEach((element) =>
        element.getAnimations().forEach((animation) => animation.cancel()),
      );
  };
}
