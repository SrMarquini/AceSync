const $ = (s) => document.querySelector(s);
const icons = {
  screen: "M4 4h16q2 0 2 2v10q0 2-2 2H4q-2 0-2-2V6q0-2 2-2ZM12 18v3m-4 0h8",
  devices:
    "M7 17H3V4h17v3M6 20h2M13 9h7q1 0 1 1v10q0 1-1 1h-7q-1 0-1-1V10q0-1 1-1Zm3 9h1",
  phone: "M7 2h10q2 0 2 2v16q0 2-2 2H7q-2 0-2-2V4q0-2 2-2Zm4 17h2",
  bot: "M5 7h14q2 0 2 2v9q0 2-2 2H5q-2 0-2-2V9q0-2 2-2ZM12 7V3H9m0 9v3m6-3v3M1 12v3m22-3v3",
  clock: "M3 12a9 9 0 1 0 9-9 9 9 0 0 0-9 9Zm9-5v5l4 2",
  plus: "M5 12h14M12 5v14",
  close: "M5 5l14 14M19 5 5 19",
  settings:
    "M10 2h4l1 3 2 1 3-.3 2 3.5-2 2v2l2 2-2 3.5-3-.5-2 1-1 3h-4l-1-3-2-1-3 .5-2-3.5 2-2v-2l-2-2 2-3.5 3 .3 2-1Zm-1 10a3 3 0 1 0 6 0 3 3 0 0 0-6 0",
  help: "M2 12a10 10 0 1 0 20 0 10 10 0 0 0-20 0Zm7-3a3 3 0 1 1 5 2c-1 1-2 1-2 3m0 3h.1",
  eye: "M2 12Q12-3 22 12 12 27 2 12Zm7 0a3 3 0 1 0 6 0 3 3 0 0 0-6 0",
  pointer: "M4 3l6 17 3-7 7-3Z",
  expand: "M3 9V3h6m6 0h6v6m0 6v6h-6m-6 0H3v-6",
  camera: "M3 7h4l2-3h6l2 3h4v13H3Zm5 6a4 4 0 1 0 8 0 4 4 0 0 0-8 0",
  flash: "M14 2 4 14h7l-1 8 10-12h-7Z",
  rotate: "M4 10a8 8 0 1 1 1 7M4 4v6h6M9 13l4-4 4 4-4 4Z",
  palette:
    "M12 22a10 10 0 1 1 10-10q0 4-4 4h-3q-3 0-2 3t-1 3ZM7 12h.1M10 7h.1M16 8h.1",
  volume: "M3 9h4l5-4v14l-5-4H3Zm13 0q3 3 0 6m3-9q6 6 0 12",
  mute: "M3 9h4l5-4v14l-5-4H3Zm13 0 6 6m0-6-6 6",
  wifi: "M2 8q10-9 20 0M5 12q7-6 14 0m-11 4q4-4 8 0m-4 3h.1",
  battery: "M2 7h17v10H2Zm20 4v2M5 10v4m3-4v4m3-4v4m3-4v4",
  usb: "M12 20V3l-2 2m2-2 2 2M6 9v4l6 4m6-10v4l-6 4m-2 5a2 2 0 1 0 4 0 2 2 0 0 0-4 0M5 8h2v1H5Zm12-2h2v2h-2Z",
  more: "M5 12h.5m6.5 0h.5m6.5 0h.5",
  stop: "M5 5h14v14H5Z",
  record:
    "M3 12a9 9 0 1 0 18 0 9 9 0 0 0-18 0ZM8 12a4 4 0 1 0 8 0 4 4 0 0 0-8 0",
};
function icon(k) {
  return (
    '<svg class="ico" aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linejoin="round" stroke-linecap="round"><path d="' +
    icons[k] +
    '"/></svg>'
  );
}
document.querySelectorAll("[data-icon]").forEach((el) => {
  if (!el.textContent) el.classList.add("icon");
  el.insertAdjacentHTML("afterbegin", icon(el.dataset.icon));
});
const phones = [
  ["iPhone 16", "iOS", "USB-C", "Wi-Fi", "1179 × 2556", "86%"],
  ["Pixel 9", "Android", "USB-C", "USB-C", "1080 × 2424", "72%"],
];
let index = 0,
  mode = "view",
  connected = true,
  reason = "",
  audio = true,
  recording = false,
  rotated = false,
  start = Date.now(),
  until = 0,
  toastTimer;
const events = ["iPhone 16 · Sessão iniciada"];
const dialog = $("dialog");
function notice(text) {
  events.unshift(phones[index][0] + " · " + text);
  $("#toast").textContent = text;
  $("#toast").hidden = false;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => ($("#toast").hidden = true), 2500);
}
function modal(title, body) {
  $("#dt").textContent = title;
  $("#content").innerHTML = body;
  if (!dialog.open) dialog.showModal();
}
function btn(action, label, primary = false) {
  return (
    '<button class="btn ' +
    (primary ? "primary" : "") +
    '" data-action="' +
    action +
    '">' +
    label +
    "</button>"
  );
}
function sym(id, name, label) {
  const b = $(id);
  b.innerHTML = icon(name);
  b.classList.add("icon");
  b.title = label;
  b.setAttribute("aria-label", label);
}
function setMode(m) {
  mode = m;
  until = m === "agent" ? Date.now() + 60000 : 0;
}
function clock() {
  if (mode === "agent" && Date.now() >= until) {
    setMode("view");
    notice("Autorização expirada");
    render();
  }
  const n = Math.floor((Date.now() - start) / 1000);
  $("#duration").textContent = connected
    ? [Math.floor(n / 3600), Math.floor(n / 60) % 60, n % 60]
        .map((x) => String(x).padStart(2, "0"))
        .join(":")
    : "";
  if (mode === "agent")
    $("#hint").textContent =
      "Codex · Mirract Lab · " +
      Math.ceil((until - Date.now()) / 1000) +
      " s restantes";
}
function render() {
  const [name, os, video, input, res, battery] = phones[index],
    live = connected;
  $("#devices").innerHTML = phones
    .map(
      ([n], i) =>
        '<button class="dev ' +
        (index === i ? "on" : "") +
        '" data-action="select' +
        i +
        '">' +
        icon("phone") +
        "<span>" +
        n +
        "<small>" +
        (i === index && live ? "Conectado" : "Desconectado") +
        '</small></span><i class="dot ' +
        (i === index && live ? "live" : "") +
        '"></i></button>',
    )
    .join("");
  $("#device").textContent =
    reason === "Sem dispositivo" ? "Nenhum aparelho" : name;
  $("#mini").hidden = reason === "Sem dispositivo";
  $("#platform").textContent =
    reason === "Sem dispositivo"
      ? "Selecione uma fonte"
      : os + " · " + (live ? "Conectado" : "Desconectado");
  $("#status").innerHTML =
    '<i class="dot ' +
    (live ? "live" : "") +
    '"></i>' +
    (live
      ? recording
        ? "Gravando"
        : mode === "agent"
          ? "Codex no controle"
          : mode === "manual"
            ? "Controle manual"
            : "Ao vivo"
      : reason || "Desconectado");
  $("#end").dataset.action =
    reason === "Sem dispositivo" ? "devices" : "toggle";
  $("#end").innerHTML = live ? icon("stop") + "Encerrar" : "Conectar";
  $("#transport").innerHTML = live ? icon("usb") + video : "";
  $("#phone").hidden = $(".dock").hidden = !live;
  $("#empty").hidden = live;
  $("#empty h2").textContent = reason || "Sem conexão";
  $("#empty p").textContent =
    "Escolha uma fonte para iniciar outra sessão simulada.";
  $(".stage").classList.toggle("rotated", rotated);
  $("#phone").classList.toggle("android", !!index);
  $("#info").innerHTML = [
    ["Vídeo", video, "usb"],
    ["Entrada", input, index ? "usb" : "wifi"],
    ["Resolução", rotated ? res.split(" × ").reverse().join(" × ") : res],
    ["Bateria", battery, "battery"],
  ]
    .map(
      ([k, v, i]) =>
        '<div class="stat">' +
        k +
        "<b>" +
        (live ? (i ? icon(i) : "") + v : "—") +
        "</b></div>",
    )
    .join("");
  for (const m of ["view", "manual"]) {
    let b = $("[data-action=" + m + "]");
    b.disabled = !live;
    b.setAttribute("aria-pressed", mode === m);
  }
  $("#hint").textContent = !live
    ? "Conecte um dispositivo para liberar o controle."
    : mode === "view"
      ? "Apenas visualização. Nenhum comando será enviado."
      : "Você controla o aparelho pelo mouse e teclado.";
  $("#agent").disabled = !live;
  $("#agent").innerHTML =
    mode === "agent"
      ? icon("pointer") + "Retomar controle"
      : icon("bot") + "Autorizar agente";
  sym(
    "#audio",
    audio ? "volume" : "mute",
    audio ? "Silenciar" : "Ativar áudio",
  );
  sym(
    "#record",
    recording ? "stop" : "record",
    recording ? "Parar gravação" : "Simular gravação",
  );
  $("#record").classList.toggle("active", recording);
  $("#numbers").innerHTML =
    '<div class="num">' +
    ["FPS", "Latência", "Áudio"]
      .map(
        (k, i) =>
          "<div><small>" +
          k +
          "</small><b>" +
          (live ? ["60", "2,6 ms", audio ? "48 kHz" : "Mudo"][i] : "—") +
          "</b></div>",
      )
      .join("") +
    "</div>";
  $("#graph").style.visibility = live ? "visible" : "hidden";
  clock();
}
const path =
  "M0 30 " +
  [
    28, 30, 23, 24, 27, 13, 29, 27, 32, 30, 31, 24, 29, 31, 34, 29, 23, 28, 31,
    26, 6, 31, 28, 27, 25, 29, 26, 22, 26, 24, 26, 19, 23, 9, 27, 30, 27, 21,
    27, 25,
  ]
    .map((y, i) => "L" + (i + 1) * 6.5 + " " + y)
    .join(" ");
$("#graph").innerHTML =
  '<defs><linearGradient id="gold" x2="0" y2="1"><stop stop-color="#d4af37" stop-opacity=".36"/><stop offset="1" stop-color="#d4af37" stop-opacity="0"/></linearGradient></defs><path fill="url(#gold)" d="' +
  path +
  'V50H0Z"/><path stroke="#d4af37" stroke-width="1.6" fill="none" d="' +
  path +
  '"/>';
function reset(live, why = "") {
  connected = live;
  reason = why;
  setMode("view");
  rotated = recording = false;
  start = Date.now();
  audio = true;
}
function expand() {
  const wide = document.body.classList.toggle("wide");
  document
    .querySelectorAll("header,.sidebar,.title,.inspector")
    .forEach((el) => (el.inert = wide));
  sym(
    "#expand",
    wide ? "close" : "expand",
    wide ? "Restaurar prévia" : "Ampliar prévia",
  );
  $("#expand").focus();
}
document.addEventListener("keydown", (e) => {
  if (
    e.key === "Escape" &&
    !dialog.open &&
    document.body.classList.contains("wide")
  )
    expand();
});
document.addEventListener("click", (e) => {
  const b = e.target.closest("button");
  if (!b) return;
  const a = b.dataset.action;
  if (a === "devices" && document.body.classList.contains("wide")) expand();
  if (a === "devices")
    return modal(
      "Dispositivos",
      "<p>Escolha uma fonte de demonstração. A troca encerra a sessão anterior.</p>" +
        phones
          .map(([n], i) =>
            btn("select" + i, n + (connected && i === index ? " · Atual" : "")),
          )
          .join("") +
        btn("lost", "Simular perda de conexão"),
    );
  if (a === "history")
    return modal(
      "Atividade",
      "<p>Eventos simulados desta visita, do mais recente ao mais antigo.</p><ol>" +
        events.map((t) => "<li>" + t + "</li>").join("") +
        "</ol>",
    );
  if (a === "settings" || a === "options")
    return modal(
      "Cenários de teste",
      "<p>Experimente os estados do painel sem conectar o celular.</p>" +
        btn("lost", "Conexão perdida") +
        btn("unavailable", "Motor indisponível") +
        btn("none", "Sem dispositivo") +
        btn("restart", "Reiniciar demonstração", true),
    );
  if (a === "help")
    return modal(
      "Sobre a simulação",
      '<p>Escolha uma fonte, gire a prévia e alterne o controle. Áudio, imagens, métricas e gravações são fictícios. Nenhum arquivo é salvo. Esc restaura a prévia.</p><a href="../design/index.html">Conhecer o Design System</a>',
    );
  if (a === "agents" && mode !== "agent")
    return modal(
      "Autorizar o Codex?",
      connected
        ? "<p>Simule uma sessão de 60 segundos no Mirract Lab com leitura da tela, toques e teclado. Você pode retomar o controle a qualquer momento.</p>" +
            btn("allow", "Autorizar por 60 s", true) +
            btn("close", "Cancelar")
        : "<p>Conecte uma fonte primeiro.</p>" + btn("devices", "Dispositivos"),
    );
  if (dialog.open) dialog.close();
  if (a === "close") return;
  if (a === "studio") return $("main").scrollIntoView();
  if (a === "expand") {
    if (mode === "agent" && !document.body.classList.contains("wide")) {
      setMode("view");
      notice("Autorização encerrada · Apenas visualização");
      render();
    }
    return expand();
  }
  if (a.startsWith("select")) {
    let i = Number(a.at(-1));
    if (i === index && connected) return;
    index = i;
    reset(true);
    notice("Sessão iniciada");
  }
  if (["lost", "unavailable", "none"].includes(a)) {
    reset(
      false,
      {
        lost: "Conexão perdida",
        unavailable: "Motor indisponível",
        none: "Sem dispositivo",
      }[a],
    );
    notice(reason);
  }
  if (a === "restart") {
    index = 0;
    reset(true);
    notice("Demonstração reiniciada");
  }
  if (a === "toggle") {
    reset(!connected);
    notice(connected ? "Sessão iniciada" : "Sessão encerrada");
  }
  if (connected) {
    if (a === "view" || a === "manual" || a === "agents" || a === "allow") {
      setMode(a === "allow" ? "agent" : a === "agents" ? "manual" : a);
      notice(
        mode === "view"
          ? "Modo de observação"
          : mode === "agent"
            ? "Codex autorizado"
            : "Controle manual",
      );
    }
    if (a === "rotate") {
      rotated = !rotated;
      setMode("view");
      notice("Tela girada · Apenas visualização");
    }
    if (a === "audio") {
      audio = !audio;
      notice(audio ? "Áudio ativo" : "Áudio silenciado");
    }
    if (a === "snapshot") notice("Captura simulada · Nenhum arquivo salvo");
    if (a === "record") {
      recording = !recording;
      notice(
        recording
          ? "Gravação simulada iniciada"
          : "Gravação simulada encerrada",
      );
    }
  }
  render();
});
render();
setInterval(clock, 500);
