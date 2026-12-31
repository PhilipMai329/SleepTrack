// Cerveau animé de l'accueil.
export default function initializeBrain(root) {
  const lifecycle = new AbortController();
  const observers = [];
  let disposed = false;
  function listen(target, event, handler, options = {}) {
    target.addEventListener(event, handler, {
      ...options,
      signal: lifecycle.signal,
    });
  }
  const storageKey = "sleeptrack.home.v1";
  const scene = root.querySelector(".sb-stage");
  const canvas = root.querySelector("canvas");
  const ctx = canvas.getContext("2d");
  const bubbles = [...root.querySelectorAll(".sb-bubble")];
  const detail = root.querySelector(".sb-detail");
  const detailTitle = detail.querySelector("h2");
  const detailBody = detail.querySelector("p");
  const detailSource = detail.querySelector("a");
  const reduced = matchMedia("(prefers-reduced-motion: reduce)");
  const habitSources = [
    "healthy",
    "healthy",
    "causes",
    "healthy",
    "healthy",
    "causes",
  ];
  const habits = bubbles.map((bubble, index) => [
    bubble.querySelector("span").textContent.trim(),
    bubble.dataset.detail,
    habitSources[index],
  ]);
  const initialPositions = [
    [0.23, 0.14],
    [0.77, 0.14],
    [0.11, 0.48],
    [0.89, 0.48],
    [0.23, 0.83],
    [0.77, 0.83],
  ];
  const positions = initialPositions.map((p) => ({
    x: p[0],
    y: p[1],
    pinned: false,
  }));
  const settings = {
    speed: 0.75,
    reaction: 42,
    brilliance: 1.1,
  };
  let selected = null;
  let paused = reduced.matches;
  let messageTimer = null;
  let width = 0,
    height = 0,
    time = 0,
    last = 0,
    frame = null,
    inView = true;
  let tiltX = 0,
    tiltY = 0;
  const pointer = {
    x: -1000,
    y: -1000,
    active: false,
  };
  let points = [];
  let filaments = [];
  const projected = [];
  const palette = ["#8caaff", "#b77fff", "#ff855f", "#d5beff", "#78cfff"];
  const sprites = palette.map((color) => {
    if (!ctx) return null;
    const c = document.createElement("canvas");
    c.width = c.height = 64;
    const g = c.getContext("2d");
    if (!g) return null;
    const gradient = g.createRadialGradient(32, 32, 0, 32, 32, 32);
    gradient.addColorStop(0, "#fff");
    gradient.addColorStop(0.025, color);
    gradient.addColorStop(0.15, color + "d9");
    gradient.addColorStop(0.4, color + "50");
    gradient.addColorStop(1, color + "00");
    g.fillStyle = gradient;
    g.fillRect(0, 0, 64, 64);
    return c;
  });
  const bloom = document.createElement("canvas"),
    bloomCtx = bloom.getContext("2d");

  function save() {
    try {
      sessionStorage.setItem(
        storageKey,
        JSON.stringify({
          selected,
          positions,
        }),
      );
    } catch {
    }
  }

  function select(index, persist = true) {
    clearTimeout(messageTimer);
    messageTimer = null;
    selected = index;
    detail.hidden = index === null;
    bubbles.forEach((b, i) => {
      b.setAttribute("aria-pressed", String(i === index));
      b.setAttribute("aria-expanded", String(i === index));
      b.setAttribute("aria-controls", "sb-popover-detail");
    });
    if (index !== null) {
      detailTitle.textContent = habits[index][0];
      detailBody.textContent = habits[index][1];
      detailSource.href =
        habits[index][2] === "causes"
          ? "https://www.nhlbi.nih.gov/health/insomnia/causes"
          : "https://www.nhlbi.nih.gov/health/sleep-deprivation/healthy-sleep-habits";
    }
    draw(0);
    positionDetail();
    if (persist && index !== null && !reduced.matches)
      detail.animate(
        [
          {
            opacity: 0,
            transform: "translateY(5px) scale(.97)",
          },
          {
            opacity: 1,
            transform: "translateY(0) scale(1)",
          },
        ],
        {
          duration: 180,
          easing: "ease-out",
        },
      );
    if (index !== null)
      messageTimer = setTimeout(() => {
        const previous = selected;
        const returnFocus = detail.contains(document.activeElement);
        select(null);
        if (returnFocus && previous !== null)
          bubbles[previous].focus({
            preventScroll: true,
          });
      }, 4000);
    if (persist) save();
  }

  function restore(saved) {
    if (!saved) return;
    if (Array.isArray(saved.positions) && saved.positions.length === 6)
      saved.positions.forEach((p, i) => {
        if (Number.isFinite(p.x) && Number.isFinite(p.y))
          Object.assign(positions[i], {
            x: Math.max(0.05, Math.min(0.95, p.x)),
            y: Math.max(0.08, Math.min(0.92, p.y)),
            pinned: !!p.pinned,
          });
      });
    if (
      saved.selected === null ||
      (Number.isInteger(saved.selected) &&
        saved.selected >= 0 &&
        saved.selected < 6)
    )
      selected = saved.selected;
  }

  function positionDetail() {
    if (selected === null || !width || detail.hidden) return;
    const button = bubbles[selected],
      bx = parseFloat(button.style.left) || positions[selected].x * width,
      by = parseFloat(button.style.top) || positions[selected].y * height;
    const radius = button.offsetWidth / 2,
      w = detail.offsetWidth,
      h = detail.offsetHeight,
      gap = 15,
      pad = 12;
    const candidates = [
      {
        x: bx + radius + gap,
        y: by - h / 2,
      },
      {
        x: bx - radius - gap - w,
        y: by - h / 2,
      },
      {
        x: bx - w / 2,
        y: by + radius + gap,
      },
      {
        x: bx - w / 2,
        y: by - radius - gap - h,
      },
    ];
    const overlap = (x, y, button) => {
      const r = button.offsetWidth / 2 + 6,
        cx = parseFloat(button.style.left),
        cy = parseFloat(button.style.top);
      return (
        Math.max(0, Math.min(x + w, cx + r) - Math.max(x, cx - r)) *
        Math.max(0, Math.min(y + h, cy + r) - Math.max(y, cy - r))
      );
    };
    candidates.forEach((p, i) => {
      const originalX = p.x,
        originalY = p.y;
      p.x = Math.max(pad, Math.min(width - w - pad, p.x));
      p.y = Math.max(pad, Math.min(height - h - pad, p.y));
      p.score =
        overlap(p.x, p.y, button) * 20 +
        bubbles.reduce(
          (sum, b, j) => sum + (j === selected ? 0 : overlap(p.x, p.y, b)),
          0,
        ) +
        Math.hypot(p.x - originalX, p.y - originalY) * 2 +
        i;
    });
    const best = candidates.reduce((a, b) => (a.score < b.score ? a : b));
    detail.style.left = Math.round(best.x) + "px";
    detail.style.top = Math.round(best.y) + "px";
  }

  function placeBubbles() {
    if (!width) return;
    bubbles.forEach((button, i) => {
      const r = button.offsetWidth / 2 + 8;
      const moving =
        i !== selected &&
        !paused &&
        !positions[i].pinned &&
        !button.matches(":hover") &&
        document.activeElement !== button;
      const dx = moving ? Math.sin(time * 0.55 + i * 1.7) * 5 : 0;
      const dy = moving ? Math.cos(time * 0.6 + i * 1.3) * 5 : 0;
      button.style.left =
        Math.max(r, Math.min(width - r, positions[i].x * width + dx)) + "px";
      button.style.top =
        Math.max(r, Math.min(height - r - 17, positions[i].y * height + dy)) +
        "px";
    });
    positionDetail();
  }
  function draw(delta) {
    if (
      !ctx ||
      !bloomCtx ||
      sprites.some((sprite) => sprite === null) ||
      !width ||
      !height
    )
      return;
    const ease = 1 - Math.exp(-delta * 6);
    const tx = pointer.active ? (pointer.y / height - 0.5) * 0.24 : 0;
    const ty = pointer.active ? (pointer.x / width - 0.5) * 0.3 : 0;
    tiltX += (tx - tiltX) * ease;
    tiltY += (ty - tiltY) * ease;
    const angle = Math.sin(time * 0.22) * 0.045 + tiltY;
    const ca = Math.cos(angle),
      sa = Math.sin(angle),
      cx = Math.cos(tiltX),
      sx = Math.sin(tiltX);
    const scale = Math.min(width * 0.36, height * 0.57);
    const centerX = width * 0.5,
      centerY = height * 0.51;
    const breathe = 1 + Math.sin(time * 0.75) * 0.015;
    const view = {
      centerX: centerX,
      centerY: centerY,
      scale: scale,
      cosY: ca,
      sinY: sa,
      cosX: cx,
      sinX: sx,
      breathe: breathe,
    };
    ctx.clearRect(0, 0, width, height);
    const glow = ctx.createRadialGradient(
      centerX,
      centerY,
      0,
      centerX,
      centerY,
      scale * 1.4,
    );
    glow.addColorStop(0, "rgba(133,101,255,.23)");
    glow.addColorStop(1, "rgba(169,113,225,0)");
    ctx.fillStyle = glow;
    ctx.fillRect(0, 0, width, height);
    bloomCtx.clearRect(0, 0, bloom.width, bloom.height);
    bloomCtx.globalCompositeOperation = "lighter";
    drawPoints(delta, view);
    drawConnections();
    ctx.globalCompositeOperation = "screen";
    ctx.globalAlpha = 0.72;
    ctx.drawImage(bloom, 0, 0, width, height);
    ctx.globalCompositeOperation = "lighter";
    drawHabitTrails(centerX, centerY);
    drawDust(centerX, centerY, scale);
    ctx.globalCompositeOperation = "source-over";
    ctx.globalAlpha = 1;
    placeBubbles();
  }

  function drawPoints(delta, view) {
    const stride = width < 550 ? 2 : 1;
    for (let i = 0; i < points.length; i++) {
      const p = points[i];
      const rx = p.x * view.cosY + p.z * view.sinY;
      const rz = p.z * view.cosY - p.x * view.sinY;
      const ry = p.y * view.cosX - rz * view.sinX;
      const perspective = 3 / (3 - rz);
      let x = view.centerX + rx * view.scale * perspective * view.breathe;
      let y =
        view.centerY +
        ry * view.scale * perspective * view.breathe +
        Math.sin(time * 0.5) * 3;
      const dx = x - pointer.x,
        dy = y - pointer.y,
        distance = Math.hypot(dx, dy);
      let ox = 0,
        oy = 0;
      if (pointer.active && distance < 85 && distance > 0.01) {
        const force = Math.pow(1 - distance / 85, 2) * settings.reaction;
        ox = (dx / distance) * force;
        oy = (dy / distance) * force;
      }
      const spring = 1 - Math.exp(-delta * 7);
      p.ox += (ox - p.ox) * spring;
      p.oy += (oy - p.oy) * spring;
      x += p.ox;
      y += p.oy;
      const wave = paused ? 0 : Math.sin(time * 0.8 + p.phase) * 0.7;
      const shimmer = 0.77 + 0.23 * Math.sin(time * 1.9 + p.phase);
      const pulse = Math.pow(
        Math.max(0, Math.sin(time * 1.2 + p.x * 4 - p.y * 3)),
        12,
      );
      const projection =
        projected[i] ||
        (projected[i] = {
          x: 0,
          y: 0,
        });
      projection.x = x + wave;
      projection.y = y + wave;
      if (i % stride !== 0) continue;
      ctx.globalAlpha = Math.min(
        1,
        (0.65 + p.light * 0.35) * shimmer * settings.brilliance,
      );
      ctx.fillStyle = p.color;
      const size = (0.8 + p.light * 0.9) * (width < 550 ? 0.9 : 1.1);
      ctx.fillRect(x + wave, y + wave, size, size);
      if (i % 13 === 0 && p.light > 0.62) {
        const radius =
          (4 + p.light * 6 + pulse * 7) *
          settings.brilliance *
          Math.min(1, view.scale / 285);
        let tint = i % 2;
        if (p.warm) tint = 2;
        bloomCtx.globalAlpha = 0.18 + shimmer * 0.23 + pulse * 0.26;
        bloomCtx.drawImage(
          sprites[tint],
          (x - radius) * 0.5,
          (y - radius) * 0.5,
          radius,
          radius,
        );
      }
    }
  }

  function drawConnections() {
    ctx.globalAlpha = 1;
    ctx.globalCompositeOperation = "lighter";
    ctx.lineWidth = 0.65;
    for (const edge of filaments) {
      const a = projected[edge[0]],
        b = projected[edge[1]];
      const hot = points[edge[0]].warm;
      const charge = Math.pow(Math.max(0, Math.sin(time * 1.5 + edge[2])), 9);
      ctx.strokeStyle = hot ? "#ff9b8b" : "#9cabff";
      ctx.globalAlpha = 0.08 + charge * 0.24;
      ctx.beginPath();
      ctx.moveTo(a.x, a.y);
      ctx.lineTo(b.x, b.y);
      ctx.stroke();
    }
  }

  function drawHabitTrails(centerX, centerY) {
    bubbles.forEach((b, i) => {
      const bx = parseFloat(b.style.left) || width * positions[i].x,
        by = parseFloat(b.style.top) || height * positions[i].y;
      const ex = centerX + (bx - centerX) * 0.27,
        ey = centerY + (by - centerY) * 0.25;
      const qx = (bx + ex) / 2 + (i % 2 ? 1 : -1) * width * 0.08,
        qy = (by + ey) / 2 - height * 0.12;
      const active = i === selected;
      ctx.strokeStyle = palette[i % palette.length];
      ctx.lineWidth = active ? 1 : 0.55;
      ctx.globalAlpha = active ? 0.4 : 0.17;
      ctx.beginPath();
      ctx.moveTo(ex, ey);
      ctx.quadraticCurveTo(qx, qy, bx, by);
      ctx.stroke();
      const count = width < 550 ? 32 : 66;
      for (let j = 0; j < count; j++) {
        const u = (j / count + time * (active ? 0.07 : 0.035)) % 1,
          v = 1 - u;
        const px = v * v * ex + 2 * v * u * qx + u * u * bx,
          py = v * v * ey + 2 * v * u * qy + u * u * by;
        const spread = Math.sin(j * 8.71) * 3;
        ctx.globalAlpha =
          (0.3 + 0.65 * Math.pow(Math.sin(j * 3.1), 2)) * (active ? 1 : 0.7);
        ctx.fillStyle = palette[i % palette.length];
        ctx.fillRect(px + spread, py + Math.cos(j * 4.7) * 3, 1.2, 1.2);
        if (j % 17 === 0) {
          const r = active ? 10 : 6;
          ctx.drawImage(
            sprites[i % palette.length],
            px - r,
            py - r,
            r * 2,
            r * 2,
          );
        }
      }
    });
  }

  function drawDust(centerX, centerY, scale) {
    for (let j = 0; j < (width < 550 ? 80 : 210); j++) {
      const angle = j * 2.39996 + time * 0.025;
      const r = scale * (1.05 + (j % 23) / 36);
      const px = centerX + Math.cos(angle) * r,
        py = centerY + Math.sin(angle) * r * 0.56;
      ctx.globalAlpha = 0.13 + Math.pow(Math.sin(time * 0.7 + j), 2) * 0.38;
      ctx.fillStyle = palette[j % 5];
      ctx.fillRect(px, py, j % 9 === 0 ? 2 : 1, j % 9 === 0 ? 2 : 1);
      if (j % 39 === 0) {
        ctx.globalAlpha = 0.28;
        ctx.drawImage(sprites[j % 5], px - 12, py - 12, 24, 24);
      }
    }
  }

  function tick(stamp) {
    frame = null;
    if (paused || !inView || document.hidden) return;
    if (stamp - last >= 32) {
      const dt = Math.min((stamp - last) / 1000, 0.05);
      last = stamp;
      time += dt * settings.speed;
      draw(dt);
    }
    frame = requestAnimationFrame(tick);
  }

  function updateAnimation() {
    root.classList.toggle("sb-paused", paused);
    if (disposed) return;
    if (frame !== null) cancelAnimationFrame(frame);
    frame = null;
    last = performance.now();
    placeBubbles();
    draw(0);
    if (!paused && inView && !document.hidden && ctx)
      frame = requestAnimationFrame(tick);
  }

  function resize() {
    const r = scene.getBoundingClientRect();
    width = r.width;
    height = r.height;
    if (!ctx) return;
    const dpr = Math.min(devicePixelRatio || 1, 1.5);
    canvas.width = Math.round(width * dpr);
    canvas.height = Math.round(height * dpr);
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    bloom.width = Math.max(1, Math.round(width * 0.5));
    bloom.height = Math.max(1, Math.round(height * 0.5));
    placeBubbles();
    draw(0);
  }
  bubbles.forEach((button, index) => {
    let drag = null,
      suppressClick = false;
    listen(button, "pointerdown", (e) => {
      if (e.button !== 0) return;
      drag = {
        startX: e.clientX,
        startY: e.clientY,
        x: positions[index].x,
        y: positions[index].y,
        moved: false,
      };
      button.setPointerCapture(e.pointerId);
    });
    listen(button, "pointermove", (e) => {
      if (!drag) return;
      const dx = e.clientX - drag.startX,
        dy = e.clientY - drag.startY;
      if (Math.hypot(dx, dy) > 5) drag.moved = true;
      if (!drag.moved) return;
      const r = button.offsetWidth / 2 + 8;
      positions[index].x = Math.max(
        r / width,
        Math.min(1 - r / width, drag.x + dx / width),
      );
      positions[index].y = Math.max(
        r / height,
        Math.min(1 - (r + 17) / height, drag.y + dy / height),
      );
      positions[index].pinned = true;
      button.classList.add("sb-dragging");
      placeBubbles();
      draw(0);
    });
    const finish = (e) => {
      if (!drag) return;
      suppressClick = drag.moved;
      if (drag.moved) save();
      drag = null;
      button.classList.remove("sb-dragging");
      if (button.hasPointerCapture(e.pointerId))
        button.releasePointerCapture(e.pointerId);
    };
    listen(button, "pointerup", finish);
    listen(button, "pointercancel", finish);
    listen(button, "click", () => {
      if (suppressClick) {
        suppressClick = false;
        return;
      }
      select(selected === index ? null : index);
    });
    listen(button, "keydown", (e) => {
      const steps = {
        ArrowLeft: [-12, 0],
        ArrowRight: [12, 0],
        ArrowUp: [0, -12],
        ArrowDown: [0, 12],
      };
      if (!steps[e.key]) return;
      e.preventDefault();
      const r = button.offsetWidth / 2 + 8;
      positions[index].x = Math.max(
        r / width,
        Math.min(1 - r / width, positions[index].x + steps[e.key][0] / width),
      );
      positions[index].y = Math.max(
        r / height,
        Math.min(
          1 - (r + 17) / height,
          positions[index].y + steps[e.key][1] / height,
        ),
      );
      positions[index].pinned = true;
      placeBubbles();
      draw(0);
      save();
    });
  });
  listen(scene, "pointermove", (e) => {
    const r = scene.getBoundingClientRect();
    pointer.x = e.clientX - r.left;
    pointer.y = e.clientY - r.top;
    pointer.active = true;
    root.style.setProperty("--sb-light-x", 20 + (pointer.x / width) * 25 + "%");
    root.style.setProperty(
      "--sb-light-y",
      10 + (pointer.y / height) * 18 + "%",
    );
    if (paused) draw(0.04);
  });
  listen(scene, "pointerleave", () => {
    pointer.active = false;
  });
  listen(scene, "pointercancel", () => {
    pointer.active = false;
  });
  listen(scene, "pointerup", (e) => {
    if (e.pointerType !== "mouse") pointer.active = false;
  });
  listen(detail.querySelector(".sb-close"), "click", () => {
    const previous = selected;
    select(null);
    if (previous !== null)
      bubbles[previous].focus({
        preventScroll: true,
      });
  });
  listen(root, "keydown", (e) => {
    if (e.key === "Escape" && selected !== null) {
      e.preventDefault();
      const previous = selected;
      select(null);
      bubbles[previous].focus({
        preventScroll: true,
      });
    }
  });
  listen(root, "pointerdown", (e) => {
    if (selected !== null && !e.target.closest(".sb-bubble, .sb-detail"))
      select(null);
  });
  const habitsLink = root.querySelector('[data-jump="habits"]');
  if (habitsLink) listen(habitsLink, "click", function () {
    select(1);
  });
  listen(reduced, "change", (e) => {
    paused = e.matches;
    updateAnimation();
  });
  listen(document, "visibilitychange", updateAnimation);
  const resizeObserver = new ResizeObserver(resize);
  resizeObserver.observe(scene);
  observers.push(resizeObserver);
  const intersection = new IntersectionObserver((entries) => {
    inView = entries[0].isIntersecting;
    updateAnimation();
  });
  intersection.observe(scene);
  observers.push(intersection);
  if (!ctx || !bloomCtx || sprites.some((sprite) => sprite === null)) {
    showBrainError(root);
    return () => {
      lifecycle.abort();
      observers.forEach((observer) => observer.disconnect());
    };
  }
  async function loadBrain() {
    const response = await fetch(canvas.dataset.brainSrc, {
      cache: "no-cache",
      signal: lifecycle.signal,
    });
    if (!response.ok)
      throw new Error("Les points du cerveau ne sont pas disponibles.");
    const raw = await response.json();
    if (disposed) return;
    points = raw.map((p, i) => ({
      x: p[0] / 1000,
      y: p[1] / 1000,
      z: p[2] / 1000,
      color:
        "rgb(" +
        p
          .slice(3)
          .map((v) => Math.min(255, Math.round(v * 1.2)))
          .join(",") +
        ")",
      light: Math.max(...p.slice(3)) / 255,
      warm: p[3] > p[5] * 1.04,
      phase: i * 0.73,
      ox: 0,
      oy: 0,
    }));
    const cells = new Map();
    points.forEach((p, i) => {
      const key = Math.floor(p.x * 55) + "," + Math.floor(p.y * 55);
      if (!cells.has(key)) cells.set(key, []);
      cells.get(key).push(i);
    });
    points.forEach((p, i) => {
      if (i % 4 || p.light < 0.7) return;
      const gx = Math.floor(p.x * 55),
        gy = Math.floor(p.y * 55);
      for (const [dx, dy] of [
        [1, 0],
        [0, 1],
      ]) {
        const neighbors = cells.get(gx + dx + "," + (gy + dy));
        if (!neighbors) continue;
        const k = neighbors.find(
          (k) => points[k].light > 0.6 && points[k].warm === p.warm,
        );
        if (k !== undefined) filaments.push([i, k, i * 0.41]);
      }
    });
    try {
      restore(JSON.parse(sessionStorage.getItem(storageKey)));
    } catch {
    }
    if (reduced.matches) paused = true;
    root.classList.add("home-brain-ready");
    select(selected, false);
    resize();
    updateAnimation();
  }
  loadBrain().catch((error) => {
    if (error.name !== "AbortError") showBrainError(root);
  });
  return () => {
    disposed = true;
    lifecycle.abort();
    clearTimeout(messageTimer);
    cancelAnimationFrame(frame);
    observers.forEach((observer) => observer.disconnect());
    root.classList.remove("home-brain-ready", "sb-paused");
  };
}

function showBrainError(root) {
  const message = root?.querySelector(".sb-loading");
  if (message) message.textContent = message.dataset.fallbackText;
}
