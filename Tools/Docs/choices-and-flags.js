// T-9: builds the generated part of docs/story/choices-and-flags.md from the Yarn scripts and the flag data.
// Run from the repo root:  node Tools/Docs/choices-and-flags.js
// The hand-written top of the doc (everything above the GENERATED marker) is kept as it is.
const fs = require("fs");
const path = require("path");

const root = path.resolve(__dirname, "..", "..");
const dialogue = path.join(root, "Assets/_Project/Dialogue");
const flagsDir = path.join(root, "Assets/_Project/Data/Flags");
const codeDir = path.join(root, "Assets/_Project/Code");
const docPath = path.join(root, "docs/story/choices-and-flags.md");
const marker = "<!-- GENERATED BELOW: node Tools/Docs/choices-and-flags.js -->";

function walk(dir, ext, out = []) {
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) walk(full, ext, out);
    else if (entry.name.endsWith(ext)) out.push(full);
  }
  return out;
}

const rel = (p) => path.relative(root, p).split(path.sep).join("/");
const yarnFiles = walk(dialogue, ".yarn").filter((f) => !f.includes(`${path.sep}Test${path.sep}`)).sort();

// ---- Choices: every option whose own block changes standing, the Mark or suspicion, or sets a flag. ----
function effectsOf(line) {
  const t = line.trim();
  let m;
  if ((m = t.match(/^<<standing (\S+) (-?\d+)>>/))) return `${m[1]} ${Number(m[2]) > 0 ? "+" : ""}${m[2]}`;
  if ((m = t.match(/^<<mark (\S+)>>/))) return `Mark: ${m[1]}`;
  if ((m = t.match(/^<<suspicion (-?\d+)>>/))) return `suspicion ${Number(m[1]) > 0 ? "+" : ""}${m[1]}`;
  if ((m = t.match(/^<<set_flag (\S+) (\S+)>>/))) return m[2] === "true" ? `sets ${m[1]}` : `${m[1]} = ${m[2]}`;
  if ((m = t.match(/^<<inc_flag (\S+)>>/))) return `${m[1]} +1`;
  if ((m = t.match(/^<<(anathema|anathema_gift|grant_feat \S+|join_party \S+|leave_party \S+|give_item \S+|take_item \S+|quest_complete \S+|fight \S+)>>/))) return m[1];
  return null;
}

const indent = (l) => l.match(/^\s*/)[0].length;

// Each node's effects outside its options (what happens on arriving there), for options that jump to it.
const nodeEffects = {};
for (const file of yarnFiles) {
  let node = null;
  let optionDepth = -1;
  for (const line of fs.readFileSync(file, "utf8").split(/\r?\n/)) {
    const title = line.match(/^title:\s*(\S+)/);
    if (title) { node = title[1]; nodeEffects[node] = []; optionDepth = -1; continue; }
    if (!node || line.trim() === "") continue;
    if (optionDepth >= 0 && indent(line) > optionDepth) continue;
    optionDepth = -1;
    const option = line.match(/^(\s*)->/);
    if (option) { optionDepth = option[1].length; continue; }
    const e = effectsOf(line);
    if (e) nodeEffects[node].push(e);
  }
}

let choices = "";
for (const file of yarnFiles) {
  const lines = fs.readFileSync(file, "utf8").split(/\r?\n/);
  let node = null;
  let section = "";
  for (let i = 0; i < lines.length; i++) {
    const line = lines[i];
    const title = line.match(/^title:\s*(\S+)/);
    if (title) { node = title[1]; continue; }
    const option = line.match(/^(\s*)->\s*(.*)$/);
    if (!option || !node) continue;
    const depth = option[1].length;
    const effects = [];
    let jump = null;
    for (let j = i + 1; j < lines.length; j++) {
      const next = lines[j];
      if (next.trim() === "" ) continue;
      if (next.trim() === "===" || indent(next) <= depth) break;
      const e = effectsOf(next);
      if (e) effects.push(e);
      const jm = next.trim().match(/^<<(jump|detour) (\S+)>>/);
      if (jm) jump = jm[2];
    }
    const arrival = jump && nodeEffects[jump] ? nodeEffects[jump] : [];
    if (effects.length === 0 && arrival.length === 0) continue;
    const text = option[2].replace(/\s*#\S+/g, "").replace(/\\\[/g, "[").replace(/\\\]/g, "]").replace(/<<if (.*?)>>/, "(if $1)").trim();
    const header = `\n### ${rel(file).replace("Assets/_Project/Dialogue/", "")}\n\n| Node | Choice | Effects |\n|---|---|---|\n`;
    if (section !== file) { choices += header; section = file; }
    const arrivalText = arrival.length ? ` (${arrival.join(", ")})` : "";
    const tail = jump ? `${effects.length ? "; " : ""}then ${jump}${arrivalText}` : "";
    choices += `| ${node} | ${text.replace(/\|/g, "/")} | ${effects.join(", ")}${tail} |\n`;
  }
}

// ---- Flags: every flag, what it means, what sets it and what reads it. ----
const sources = yarnFiles.map((f) => ({ file: rel(f).replace("Assets/_Project/Dialogue/", ""), text: fs.readFileSync(f, "utf8") }))
  .concat(walk(codeDir, ".cs").map((f) => ({ file: rel(f).replace("Assets/_Project/", ""), text: fs.readFileSync(f, "utf8") })));
const flags = fs.readdirSync(flagsDir).filter((f) => f.endsWith(".json")).map((f) => JSON.parse(fs.readFileSync(path.join(flagsDir, f), "utf8")))
  .filter((f) => !f.id.startsWith("flag.test-")).sort((a, b) => a.id.localeCompare(b.id));
let flagTable = "| Flag | Type | Meaning | Set by | Read by |\n|---|---|---|---|---|\n";
for (const flag of flags) {
  const id = flag.id.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
  const reads = new RegExp(`(flag|flag_int)\\("${id}"\\)|"${id}"`);
  const readers = sources.filter((s) => reads.test(s.text.replace(new RegExp(`set_flag ${id}\\b`, "g"), ""))).map((s) => s.file);
  const unique = [...new Set(readers)];
  flagTable += `| \`${flag.id}\` | ${flag.type} | ${(flag.description || "").replace(/\|/g, "/")} | ${(flag.setBy || "").replace(/\|/g, "/")} | ${unique.join(", ") || "(later releases)"} |\n`;
}

const generated = `${marker}\n\n## Every choice with a lasting effect\n\nOne row per dialogue option that changes standing, the Mark or suspicion, sets a flag, or ends a quest. Effects are the option's own (including any that depend on a check or a condition inside it), then the node it goes on to, with what that node does on arrival in brackets.\n${choices}\n## Every flag\n\n"Read by" lists the scripts and code that test the flag. Bool flags start false, int flags start at 0.\n\n${flagTable}`;
const existing = fs.existsSync(docPath) ? fs.readFileSync(docPath, "utf8") : "";
const top = existing.includes(marker) ? existing.slice(0, existing.indexOf(marker)) : existing;
fs.writeFileSync(docPath, top + generated);
console.log(`Wrote ${rel(docPath)}: ${choices.split("\n").filter((l) => l.startsWith("| ") && !l.startsWith("| Node")).length} choices, ${flags.length} flags.`);
