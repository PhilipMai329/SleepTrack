// Dessins du fond de galaxie.
export function createGalaxySprites(dark) {
  let seed = 4721;
  function random() {
    seed = (seed * 16807) % 2147483647;
    return (seed - 1) / 2147483646;
  }
  function normal() {
    return Math.sqrt(-2 * Math.log(Math.max(.00001, random()))) * Math.cos(random() * Math.PI * 2);
  }

  function galaxy(radius, tint) {
    const canvas = document.createElement('canvas');
    canvas.width = canvas.height = Math.ceil(radius * 2.5);
    const context = canvas.getContext('2d');
    context.translate(canvas.width / 2, canvas.height / 2);
    context.rotate(-.38);

    const mist = context.createRadialGradient(0, 0, 0, 0, 0, radius);
    mist.addColorStop(0, dark ? '#edd7ff47' : '#a57bc229');
    mist.addColorStop(.12, dark ? '#ad7bdd2b' : '#a57bc21f');
    mist.addColorStop(.5, dark ? '#6f4bb112' : '#a57bc20d');
    mist.addColorStop(1, '#6f4bb100');
    context.save();
    context.scale(1, .52);
    context.fillStyle = mist;
    context.beginPath();
    context.arc(0, 0, radius, 0, Math.PI * 2);
    context.fill();
    context.restore();

    for (let i = 0; i < 2600; i++) {
      const distance = Math.pow(random(), .8) * radius;
      const arm = i % 3 * Math.PI * 2 / 3;
      const angle = arm + distance / radius * Math.PI * 3.3 + normal() * (.12 + .18 * distance / radius);
      const x = Math.cos(angle) * distance + normal() * radius * .012;
      const y = Math.sin(angle) * distance * .48 + normal() * radius * .014;
      context.fillStyle = i % 9 === 0 ? (dark ? '#fff1dd' : '#94718c') : i % 3 === 0 ? (dark ? '#f0e4ff' : '#80629b') : tint;
      context.globalAlpha = (.3 + random() * .65) * (1 - distance / radius * .6);
      context.beginPath();
      context.arc(x, y, .3 + random() * .85, 0, Math.PI * 2);
      context.fill();
    }
    for (let i = 0; i < 520; i++) {
      context.fillStyle = dark ? '#fff1e4' : '#9975ac';
      context.globalAlpha = .2 + random() * .55;
      context.beginPath();
      context.arc(normal() * radius * .075, normal() * radius * .043, .3 + random() * .7, 0, Math.PI * 2);
      context.fill();
    }
    context.globalAlpha = 1;
    const core = context.createRadialGradient(0, 0, 0, 0, 0, radius * .14);
    core.addColorStop(0, dark ? '#fff1e8e6' : '#a47bb46b');
    core.addColorStop(.15, dark ? '#f6ddff80' : '#a47bb440');
    core.addColorStop(1, '#dcb4ff00');
    context.fillStyle = core;
    context.beginPath();
    context.arc(0, 0, radius * .14, 0, Math.PI * 2);
    context.fill();
    return canvas;
  }

  function fog(color) {
    const canvas = document.createElement('canvas');
    canvas.width = 1000;
    canvas.height = 500;
    const context = canvas.getContext('2d');
    for (let i = 0; i < 24; i++) {
      const x = 65 + i * 38;
      const y = 240 + Math.sin(i * .43) * 58 + normal() * 15;
      const radius = 78 + random() * 46;
      context.save();
      context.translate(x, y);
      context.scale(1.35, .62 + random() * .25);
      const cloud = context.createRadialGradient(0, 0, 0, 0, 0, radius);
      cloud.addColorStop(0, `rgba(${color},.16)`);
      cloud.addColorStop(.4, `rgba(${color},.09)`);
      cloud.addColorStop(1, `rgba(${color},0)`);
      context.fillStyle = cloud;
      context.beginPath();
      context.arc(0, 0, radius, 0, Math.PI * 2);
      context.fill();
      context.restore();
    }
    return canvas;
  }

  return {
    galaxies: [
      { image: galaxy(260, dark ? '#ba9ae9' : '#997ab5'), x: .73, y: .34, speed: .4 },
      { image: galaxy(155, dark ? '#98b4ef' : '#7f92b9'), x: .16, y: .78, speed: .65 }
    ],
    fog: [
      { image: fog('145,98,191'), x: .65, y: .35, speed: .22 },
      { image: fog('85,128,177'), x: .2, y: .69, speed: .32 },
      { image: fog('151,93,157'), x: .9, y: .7, speed: .18 }
    ]
  };
}

export function releaseGalaxySprites(sprites) {
  if (!sprites) return;
  for (const { image } of [...sprites.galaxies, ...sprites.fog]) {
    image.width = image.height = 0;
  }
}
