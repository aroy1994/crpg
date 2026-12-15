#!/usr/bin/env node
// CC-0b (Batch 11): copies the Blender 2 side session's output into this checkout.
//
//   node Tools/Blender/import_blender2.js [--from <folder>] [--scripts-only] [--dry-run] [--sheet-max-kb N]
//
// From C:\Users\antho\CRPG-blender-out (or --from):
//   build scripts and notes (text only)   -> Tools/Blender/Blender2/<Set>/            committed
//   <Set>/fbx/*.fbx                        -> Assets/_Project/Art/Generated/Blender/b2-<set>/Models/     git-ignored
//   <Set>/maps/**/T_*_{BaseColor,Normal,Mask,Emission}.png
//                                          -> Assets/_Project/Art/Generated/Blender/b2-<set>/Textures/   git-ignored
//   materials/maps/**  (same four maps)    -> Assets/_Project/Art/Generated/Blender/b2-materials/Textures/ git-ignored
//   one contact sheet per set, if small    -> Tools/Blender/Previews/b2-<set>-sheet.png
//
// Left behind to save room: Height and ORM maps, the raw bake/ passes, GLB and .blend files, previews, logs.
// The old tracked pieces in Art/Generated/{Town,Boomtown,...}/ are never touched: every target is under one of the
// three roots above, and the script refuses to write anywhere else.
// Safe to run again: a file with the same size and a target at least as new is skipped. It takes whatever sets are
// present (the Mine and Figures sets were still being finished when this was written) and says what was missing.
// Unity then makes the materials and prefabs: -executeMethod Crpg.Editor.Blender2Importer.ImportFromCommandLine

'use strict';
const fs = require('fs');
const path = require('path');

const args = process.argv.slice(2);
const flag = (name) => args.includes(name);
const value = (name, fallback) => (args.includes(name) ? args[args.indexOf(name) + 1] : fallback);

const repo = path.resolve(__dirname, '..', '..');
const source = path.resolve(value('--from', 'C:/Users/antho/CRPG-blender-out'));
const scriptsOnly = flag('--scripts-only');
const dryRun = flag('--dry-run');
const sheetMaxBytes = Number(value('--sheet-max-kb', '1024')) * 1024;

// The sets of docs/systems/blender-2.md, in the order they were built. Keep in step with Blender2Names.Sets (C#).
const SETS = ['Town', 'Boomtown', 'Market', 'Elder', 'Nature', 'Dressing', 'Life', 'Story', 'Props', 'Mine', 'Figures'];
// Folders that hold shared build code or the material library's recipes: scripts only.
const SHARED = ['_lib', '_props', 'materials'];
const TOP_FILES = ['SUMMARY.md', 'BRIEF.md', 'old_sizes.md'];

const SCRIPT_EXTENSIONS = new Set(['.py', '.sh', '.md', '.json', '.txt', '.example']);
const SKIP_FOLDERS = new Set(['fbx', 'glb', 'maps', 'blend', 'previews', 'review', 'report', 'log', '__pycache__', 'bake']);
const MAPS = /^T_.+_(BaseColor|Normal|Mask|Emission)\.png$/;

const scriptRoot = path.join(repo, 'Tools', 'Blender', 'Blender2');
const assetRoot = path.join(repo, 'Assets', '_Project', 'Art', 'Generated', 'Blender');
const previewRoot = path.join(repo, 'Tools', 'Blender', 'Previews');
const ALLOWED_ROOTS = [scriptRoot, previewRoot];

function assetFolder(set) {
  return path.join(assetRoot, set === 'materials' ? 'b2-materials' : 'b2-' + set.toLowerCase());
}

/** Every write goes through here: only the script folder, the previews folder and Blender/b2-* are allowed. */
function checkTarget(target) {
  const resolved = path.resolve(target);
  const inScripts = ALLOWED_ROOTS.some((root) => resolved.startsWith(root + path.sep));
  const relative = path.relative(assetRoot, resolved);
  const inAssets = !relative.startsWith('..') && relative.split(path.sep)[0].startsWith('b2-');
  if (!inScripts && !inAssets) {
    throw new Error('Refusing to write outside the Blender 2 folders: ' + resolved);
  }
}

const totals = {};
function count(set, kind, what, bytes) {
  const row = (totals[set] = totals[set] || {});
  const cell = (row[kind] = row[kind] || { copied: 0, skipped: 0, bytes: 0 });
  cell[what] += 1;
  cell.bytes += bytes;
}

function copy(from, to, set, kind) {
  checkTarget(to);
  const info = fs.statSync(from);
  if (fs.existsSync(to)) {
    const have = fs.statSync(to);
    // A second of slack: the copied time is rounded.
    if (have.size === info.size && have.mtimeMs + 1000 >= info.mtimeMs) {
      count(set, kind, 'skipped', info.size);
      return;
    }
  }

  if (!dryRun) {
    fs.mkdirSync(path.dirname(to), { recursive: true });
    fs.copyFileSync(from, to);
    // Keep the source's time, so the next run can tell an unchanged file.
    fs.utimesSync(to, info.atime, info.mtime);
  }

  count(set, kind, 'copied', info.size);
}

/** Text files of a set folder, and of its sub-folders that aren't output (Props/Breach has its own build.py). */
function copyScripts(folder, target, set) {
  for (const entry of fs.readdirSync(folder, { withFileTypes: true })) {
    const from = path.join(folder, entry.name);
    if (entry.isDirectory()) {
      if (!SKIP_FOLDERS.has(entry.name)) {
        copyScripts(from, path.join(target, entry.name), set);
      }
    } else if (SCRIPT_EXTENSIONS.has(path.extname(entry.name).toLowerCase())) {
      copy(from, path.join(target, entry.name), set, 'scripts');
    }
  }
}

/** All four-map textures under a maps folder, whatever its layout (flat, or one folder per piece), without bake/. */
function findMaps(folder, found) {
  if (!fs.existsSync(folder)) {
    return found;
  }

  for (const entry of fs.readdirSync(folder, { withFileTypes: true })) {
    const from = path.join(folder, entry.name);
    if (entry.isDirectory()) {
      if (entry.name !== 'bake') {
        findMaps(from, found);
      }
    } else if (MAPS.test(entry.name)) {
      found.push(from);
    }
  }

  return found;
}

function smallestSheet(folder) {
  const sheets = [];
  for (const sub of ['review', 'previews']) {
    const dir = path.join(folder, sub);
    if (fs.existsSync(dir)) {
      for (const name of fs.readdirSync(dir)) {
        if (/^_sheet.*\.png$/.test(name)) {
          sheets.push(path.join(dir, name));
        }
      }
    }
  }

  sheets.sort((a, b) => fs.statSync(a).size - fs.statSync(b).size);
  return sheets[0];
}

if (!fs.existsSync(source)) {
  console.error('No Blender 2 output at ' + source);
  process.exit(1);
}

const missing = [];
const notes = [];
for (const set of [...SETS, ...SHARED]) {
  const folder = path.join(source, set);
  if (!fs.existsSync(folder)) {
    missing.push(set + ' (no folder)');
    continue;
  }

  copyScripts(folder, path.join(scriptRoot, set), set);
  // The Unity importer and the tests read the library's tile sizes from the copied library.json and trims.json.
  if (set === 'materials' && !fs.existsSync(path.join(folder, 'library.json'))) {
    missing.push('materials/library.json');
  }

  if (SETS.includes(set) && !fs.existsSync(path.join(folder, 'NOTES.md'))) {
    notes.push(set + ': no NOTES.md yet (the set may still be in progress)');
  }

  if (scriptsOnly) {
    continue;
  }

  if (SETS.includes(set)) {
    const fbxFolder = path.join(folder, 'fbx');
    const models = fs.existsSync(fbxFolder) ? fs.readdirSync(fbxFolder).filter((n) => n.toLowerCase().endsWith('.fbx')) : [];
    if (models.length === 0) {
      missing.push(set + ' (no FBX yet)');
    }

    for (const name of models) {
      copy(path.join(fbxFolder, name), path.join(assetFolder(set), 'Models', name), set, 'fbx');
    }
  }

  for (const map of findMaps(path.join(folder, 'maps'), [])) {
    copy(map, path.join(assetFolder(set), 'Textures', path.basename(map)), set, 'maps');
  }

  const sheet = smallestSheet(folder);
  if (sheet && fs.statSync(sheet).size <= sheetMaxBytes) {
    copy(sheet, path.join(previewRoot, 'b2-' + set.toLowerCase().replace(/^_/, '') + '-sheet.png'), set, 'sheet');
  } else if (sheet) {
    notes.push(`${set}: contact sheet left behind (${(fs.statSync(sheet).size / 1048576).toFixed(1)} MB, over the limit)`);
  }
}

for (const name of TOP_FILES) {
  const from = path.join(source, name);
  if (fs.existsSync(from)) {
    copy(from, path.join(scriptRoot, name), '(top)', 'scripts');
  }
}

const megabytes = (bytes) => (bytes / 1048576).toFixed(1).padStart(7);
const cell = (c) => (c ? `${String(c.copied).padStart(4)} new ${String(c.skipped).padStart(4)} same ${megabytes(c.bytes)} MB` : ' '.repeat(28) + '-');
console.log((dryRun ? 'DRY RUN. ' : '') + 'From ' + source);
console.log('Set'.padEnd(11) + ' | ' + 'scripts'.padEnd(29) + ' | ' + 'FBX'.padEnd(29) + ' | ' + 'maps'.padEnd(29));
let all = 0;
let assets = 0;
for (const set of Object.keys(totals)) {
  const row = totals[set];
  console.log(set.padEnd(11) + ' | ' + cell(row.scripts) + ' | ' + cell(row.fbx) + ' | ' + cell(row.maps));
  for (const kind of Object.keys(row)) {
    all += row[kind].bytes;
    assets += kind === 'fbx' || kind === 'maps' ? row[kind].bytes : 0;
  }
}

console.log(`In all ${megabytes(all).trim()} MB here, ${megabytes(assets).trim()} MB of it git-ignored FBX and maps under Art/Generated/Blender/b2-*.`);
console.log(missing.length ? 'Missing: ' + missing.join('; ') : 'Missing: nothing');
for (const note of notes) {
  console.log('Note: ' + note);
}
