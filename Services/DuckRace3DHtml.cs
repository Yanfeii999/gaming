namespace MiniGameHub.Services;

public static class DuckRace3DHtml
{
    public static string GetHtml() => """
<!DOCTYPE html>
<html lang="vi">
<head>
<meta charset="utf-8" />
<meta name="viewport" content="width=device-width, initial-scale=1.0" />
<style>
  html, body { margin: 0; padding: 0; width: 100%; height: 100%; overflow: hidden; background: #0b2942; font-family: 'Segoe UI', sans-serif; }
  #canvas-container { width: 100%; height: 100%; }
</style>
<script src="https://unpkg.com/three@0.160.0/build/three.min.js"></script>
</head>
<body>
<div id="canvas-container"></div>
<script>
let scene, camera, renderer, waterMesh, waterTex;
let ducks = [];
let sceneryItems = [];
let startDockGroup, finishLineGroup;
let duckNames = [];
let durationSec = 30;
let isChristmas = false;
let isRacing = false;
let isPaused = false;
let elapsedSec = 0;
let lastTime = 0;
const SCROLL_SPEED = 14.0; // Infinite fast river speed

const DUCK_COLORS = [0xfacc15, 0x38bdf8, 0xf472b6, 0x4ade80, 0xfb923c, 0xc084fc];

function initThree() {
  const container = document.getElementById('canvas-container');
  scene = new THREE.Scene();
  scene.background = new THREE.Color(isChristmas ? 0x1e293b : 0x38bdf8);
  scene.fog = new THREE.Fog(isChristmas ? 0x1e293b : 0x7dd3fc, 45, 130);

  camera = new THREE.PerspectiveCamera(46, container.clientWidth / container.clientHeight, 0.1, 250);
  camera.position.set(4, 11.5, 21);
  camera.lookAt(4, 0.5, 0);

  renderer = new THREE.WebGLRenderer({ antialias: true });
  renderer.setSize(container.clientWidth, container.clientHeight);
  renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
  container.appendChild(renderer.domElement);

  const ambient = new THREE.AmbientLight(0xffffff, 0.85);
  scene.add(ambient);

  const sun = new THREE.DirectionalLight(0xfffbeb, 1.1);
  sun.position.set(15, 30, 20);
  scene.add(sun);

  window.addEventListener('resize', () => {
    camera.aspect = container.clientWidth / container.clientHeight;
    camera.updateProjectionMatrix();
    renderer.setSize(container.clientWidth, container.clientHeight);
  });

  requestAnimationFrame(animate);
}

function clearSceneObjects() {
  if (!scene) return;
  for (let i = scene.children.length - 1; i >= 0; i--) {
    const obj = scene.children[i];
    if (obj.userData && obj.userData.isRaceObj) scene.remove(obj);
  }
  ducks = [];
  sceneryItems = [];
  startDockGroup = null;
  finishLineGroup = null;
}

function buildEnvironment() {
  clearSceneObjects();
  scene.background = new THREE.Color(isChristmas ? 0x1e293b : 0x38bdf8);
  scene.fog = new THREE.Fog(isChristmas ? 0x1e293b : 0x7dd3fc, 45, 130);

  const riverDepth = Math.max(16, duckNames.length * 2.6 + 6);

  // Infinite Scrolling Water Texture
  const wCanvas = document.createElement('canvas');
  wCanvas.width = 256; wCanvas.height = 256;
  const wctx = wCanvas.getContext('2d');
  wctx.fillStyle = isChristmas ? '#0284c7' : '#0ea5e9';
  wctx.fillRect(0, 0, 256, 256);
  wctx.strokeStyle = 'rgba(255,255,255,0.28)';
  wctx.lineWidth = 3;
  for (let i = 0; i < 18; i++) {
    const rx = (i * 43) % 230;
    const ry = (i * 57) % 240;
    wctx.beginPath();
    wctx.arc(rx, ry, 14, 0.2, Math.PI - 0.2);
    wctx.stroke();
  }
  waterTex = new THREE.CanvasTexture(wCanvas);
  waterTex.wrapS = THREE.RepeatWrapping;
  waterTex.wrapT = THREE.RepeatWrapping;
  waterTex.repeat.set(16, 4);

  const waterGeo = new THREE.PlaneGeometry(160, riverDepth + 20);
  const waterMat = new THREE.MeshPhongMaterial({ map: waterTex, shininess: 80, specular: 0xbae6fd });
  waterMesh = new THREE.Mesh(waterGeo, waterMat);
  waterMesh.rotation.x = -Math.PI / 2;
  waterMesh.position.set(10, 0, 0);
  waterMesh.userData.isRaceObj = true;
  scene.add(waterMesh);

  // Far Bank (Top)
  const bankColor = isChristmas ? 0xf1f5f9 : 0x22c55e;
  const farBank = new THREE.Mesh(new THREE.BoxGeometry(160, 1.5, 24), new THREE.MeshLambertMaterial({ color: bankColor }));
  farBank.position.set(10, 0.4, -riverDepth / 2 - 10);
  farBank.userData.isRaceObj = true;
  scene.add(farBank);

  // Scrolling Trees on Far Bank
  for (let x = -40; x <= 70; x += 8) {
    const tree = createTree();
    tree.position.set(x, 0.8, -riverDepth / 2 - 4 - (Math.abs(x) % 5));
    tree.userData.isRaceObj = true;
    scene.add(tree);
    sceneryItems.push(tree);
  }

  // Start Dock (Left) - full height from far bank to bottom of screen
  startDockGroup = new THREE.Group();
  const dock = new THREE.Mesh(new THREE.BoxGeometry(6, 0.6, riverDepth + 30), new THREE.MeshLambertMaterial({ color: 0x92400e }));
  dock.position.set(-7, 0.35, 8);
  startDockGroup.add(dock);

  const startStripe = new THREE.Mesh(new THREE.PlaneGeometry(1.2, riverDepth + 30), new THREE.MeshBasicMaterial({ color: 0xfacc15 }));
  startStripe.rotation.x = -Math.PI / 2;
  startStripe.position.set(-3.2, 0.08, 8);
  startDockGroup.add(startStripe);

  startDockGroup.userData.isRaceObj = true;
  scene.add(startDockGroup);

  // Finish Line (Hidden offscreen right until final 5s)
  finishLineGroup = new THREE.Group();
  const fc = document.createElement('canvas');
  fc.width = 64; fc.height = 256;
  const fctx = fc.getContext('2d');
  for (let y = 0; y < 16; y++) {
    for (let x = 0; x < 4; x++) {
      fctx.fillStyle = (x + y) % 2 === 0 ? '#ffffff' : '#111827';
      fctx.fillRect(x * 16, y * 16, 16, 16);
    }
  }
  const fMesh = new THREE.Mesh(
    new THREE.PlaneGeometry(2.2, riverDepth + 30),
    new THREE.MeshBasicMaterial({ map: new THREE.CanvasTexture(fc) })
  );
  fMesh.rotation.x = -Math.PI / 2;
  fMesh.position.set(0, 0.09, 8);
  finishLineGroup.add(fMesh);
  finishLineGroup.position.set(90, 0, 0);
  finishLineGroup.visible = false;
  finishLineGroup.userData.isRaceObj = true;
  scene.add(finishLineGroup);

  // Ducks lined up vertically (Z), facing +X (Right)
  const spacing = riverDepth / (duckNames.length + 1);
  duckNames.forEach((name, idx) => {
    const zPos = -riverDepth / 2 + spacing * (idx + 1);
    const duck = createDuck3D(idx + 1, name, DUCK_COLORS[idx % DUCK_COLORS.length]);
    duck.group.position.set(-2.2, 0.45, zPos);
    duck.group.userData.isRaceObj = true;
    scene.add(duck.group);
    ducks.push({
      ...duck,
      name,
      number: idx + 1,
      x: -2.2,
      targetX: -2.2,
      nextSurge: 0.3 + Math.random() * 1.0,
      phase: idx * 0.9
    });
  });
}

function createTree() {
  const g = new THREE.Group();
  const trunk = new THREE.Mesh(new THREE.CylinderGeometry(0.25, 0.35, 1.4, 6), new THREE.MeshLambertMaterial({ color: 0x78350f }));
  trunk.position.y = 0.7;
  g.add(trunk);
  const leaves = new THREE.Mesh(new THREE.ConeGeometry(1.4, 3.4, 7), new THREE.MeshLambertMaterial({ color: isChristmas ? 0x15803d : 0x16a34a }));
  leaves.position.y = 2.6;
  g.add(leaves);
  return g;
}

function createDuck3D(num, name, colorHex) {
  const group = new THREE.Group();
  const mat = new THREE.MeshPhongMaterial({ color: colorHex, shininess: 45 });

  // Body facing +X
  const body = new THREE.Mesh(new THREE.SphereGeometry(0.75, 16, 12), mat);
  body.scale.set(1.25, 0.75, 0.9);
  group.add(body);

  // Head
  const head = new THREE.Mesh(new THREE.SphereGeometry(0.46, 16, 12), mat);
  head.position.set(0.55, 0.72, 0);
  group.add(head);

  // Beak
  const beak = new THREE.Mesh(new THREE.ConeGeometry(0.18, 0.45, 8), new THREE.MeshPhongMaterial({ color: 0xf97316 }));
  beak.rotation.z = -Math.PI / 2;
  beak.position.set(1.02, 0.68, 0);
  group.add(beak);

  // Eyes
  const eyeMat = new THREE.MeshBasicMaterial({ color: 0x111827 });
  const eyeL = new THREE.Mesh(new THREE.SphereGeometry(0.07, 8, 8), eyeMat);
  eyeL.position.set(0.86, 0.85, -0.22);
  const eyeR = eyeL.clone();
  eyeR.position.z = 0.22;
  group.add(eyeL, eyeR);

  // Wings
  const wingGeo = new THREE.SphereGeometry(0.45, 10, 8);
  const wingL = new THREE.Mesh(wingGeo, mat);
  wingL.scale.set(0.9, 0.55, 0.3);
  wingL.position.set(-0.05, 0.1, -0.68);
  const wingR = wingL.clone();
  wingR.position.z = 0.68;
  group.add(wingL, wingR);

  if (isChristmas) {
    const hat = new THREE.Mesh(new THREE.ConeGeometry(0.32, 0.65, 8), new THREE.MeshLambertMaterial({ color: 0xdc2626 }));
    hat.position.set(0.52, 1.25, 0);
    group.add(hat);
  }

  // Nameplate
  const c = document.createElement('canvas');
  c.width = 256; c.height = 64;
  const ctx = c.getContext('2d');
  ctx.fillStyle = 'rgba(26, 11, 54, 0.88)';
  ctx.beginPath();
  ctx.roundRect(8, 8, 240, 48, 14);
  ctx.fill();
  ctx.strokeStyle = '#ffd13b';
  ctx.lineWidth = 4;
  ctx.stroke();
  ctx.fillStyle = '#ffffff';
  ctx.font = 'bold 26px Segoe UI';
  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';
  ctx.fillText(`#${num} ${name.substring(0, 14)}`, 128, 33);

  const sprite = new THREE.Sprite(new THREE.SpriteMaterial({ map: new THREE.CanvasTexture(c) }));
  sprite.scale.set(2.8, 0.7, 1);
  sprite.position.set(0, 1.9, 0);
  group.add(sprite);

  return { group, wingL, wingR };
}

function animate(now) {
  requestAnimationFrame(animate);
  if (!renderer || !scene || !camera) return;

  if (!lastTime) lastTime = now;
  const dt = Math.min(0.05, (now - lastTime) / 1000);
  lastTime = now;

  if (waterTex) {
    waterTex.offset.x += dt * (isRacing && !isPaused ? 1.45 : 0.25);
  }

  if (isRacing && !isPaused && ducks.length > 0) {
    elapsedSec += dt;
    const remaining = Math.max(0, durationSec - elapsedSec);

    // Scroll dock & trees infinitely to the left (-X)
    if (startDockGroup && startDockGroup.position.x > -60) {
      startDockGroup.position.x -= SCROLL_SPEED * dt;
    }
    sceneryItems.forEach(item => {
      item.position.x -= SCROLL_SPEED * dt;
      if (item.position.x < -45) item.position.x += 112;
    });

    // Ducks swim & overtake each other continuously in [-2, +11]
    ducks.forEach(d => {
      if (elapsedSec >= d.nextSurge) {
        d.targetX = -1.5 + Math.random() * 12.0;
        d.nextSurge = elapsedSec + 0.7 + Math.random() * 1.2;
        if (d.targetX > 7.5 && Math.random() < 0.3 && window.chrome?.webview) {
          window.chrome.webview.postMessage(JSON.stringify({ type: 'quack' }));
        }
      }
      const wave = Math.sin(elapsedSec * 1.4 + d.phase) * 1.2;
      d.x += ((d.targetX + wave) - d.x) * Math.min(1.0, 2.2 * dt);
      d.group.position.x = d.x;
      d.group.position.y = 0.45 + Math.sin(elapsedSec * 8 + d.phase) * 0.14;
      d.wingL.rotation.x = Math.sin(elapsedSec * 16 + d.phase) * 0.35;
      d.wingR.rotation.x = -Math.sin(elapsedSec * 16 + d.phase) * 0.35;
    });

    const ordered = [...ducks].sort((a, b) => b.x - a.x);

    // Spawn Finish Line in the final 4 seconds and scroll it past the lead duck
    if (remaining <= 4.0 && finishLineGroup) {
      if (!finishLineGroup.visible) {
        finishLineGroup.visible = true;
        finishLineGroup.position.x = ordered[0].x + Math.max(20, remaining * SCROLL_SPEED);
      } else {
        finishLineGroup.position.x -= SCROLL_SPEED * dt;
      }
    }

    if (window.chrome?.webview) {
      window.chrome.webview.postMessage(JSON.stringify({
        type: 'tick',
        remaining: remaining,
        ranking: ordered.map((d, i) => `${i + 1}. ${d.name}`).join('  •  ')
      }));
    }

    // Finish only when top 1 duck has crossed past the finish line
    if (remaining <= 0 && finishLineGroup && finishLineGroup.visible && ordered[0].x >= finishLineGroup.position.x + 1.5) {
      isRacing = false;
      const winner = ordered[0];
      if (window.chrome?.webview && winner) {
        window.chrome.webview.postMessage(JSON.stringify({
          type: 'finish',
          winner: `#${winner.number} ${winner.name}`
        }));
      }
    }
  }

  renderer.render(scene, camera);
}

window.initRace = (names, durSec, christmas) => {
  duckNames = names;
  durationSec = durSec;
  isChristmas = christmas;
  isRacing = false;
  isPaused = false;
  elapsedSec = 0;
  if (!scene) initThree();
  buildEnvironment();
};

window.startRace = () => {
  buildEnvironment();
  elapsedSec = 0;
  isPaused = false;
  isRacing = true;
};

window.pauseRace = () => { isPaused = true; };
window.resumeRace = () => { isPaused = false; };
window.resetRace = () => {
  isRacing = false;
  isPaused = false;
  elapsedSec = 0;
  buildEnvironment();
};
window.setDuration = (sec) => { durationSec = sec; };

initThree();
</script>
</body>
</html>
""";
}
