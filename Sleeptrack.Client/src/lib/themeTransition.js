// Animation du changement de thème.
export function changeThemeWithCircle(button, applyTheme) {
  if (
    window.matchMedia?.("(prefers-reduced-motion: reduce)").matches ||
    !document.startViewTransition ||
    !document.documentElement.animate
  ) {
    applyTheme();
    return null;
  }

  const bounds = button.getBoundingClientRect();
  const x = bounds.left + bounds.width / 2;
  const y = bounds.top + bounds.height / 2;
  const radius = Math.ceil(
    Math.hypot(Math.max(x, innerWidth - x), Math.max(y, innerHeight - y)),
  );
  let animation;
  let stopped = false;
  const transition = document.startViewTransition(applyTheme);

  transition.ready
    .then(() => {
      if (stopped) return;
      animation = document.documentElement.animate(
        {
          clipPath: [
            `circle(0px at ${x}px ${y}px)`,
            `circle(${radius}px at ${x}px ${y}px)`,
          ],
        },
        {
          duration: 650,
          easing: "cubic-bezier(.22,.72,.18,1)",
          pseudoElement: "::view-transition-new(root)",
        },
      );
    })
    .catch(() => {
    });
  transition.finished.catch(() => {});
  return {
    finished: transition.finished,
    cancel() {
      stopped = true;
      animation?.cancel();
      transition.skipTransition();
    },
  };
}
