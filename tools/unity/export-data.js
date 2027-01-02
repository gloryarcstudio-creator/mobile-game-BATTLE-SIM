#!/usr/bin/env node
// Exports the game data of the HTML5 prototype (DEFS, ORDER, RACES, RACE_ICON) into JSON for the Unity port,
// plus reference numbers of the prototype's seeded dice (battleDice) so the C# port can be checked against them.
// Usage: node tools/unity/export-data.js <prototype index.html> <source version, e.g. v367>
const fs = require('fs'), path = require('path'), vm = require('vm');
const [file, version] = process.argv.slice(2);
if(!file || !version){ console.error('usage: export-data.js <index.html> <version>'); process.exit(1); }
const html = fs.readFileSync(file, 'utf8');

// Each block is a top-level `const NAME = ...;` statement; DEFS spans many lines and ends at a line "};".
function grab(name){
  const at = html.indexOf('\nconst ' + name + ' = ');
  if(at < 0) throw new Error('not found: ' + name);
  const start = at + 1;
  const end = name === 'DEFS' ? html.indexOf('\n};', start) + 3 : html.indexOf('\n', start);
  return html.slice(start, end);
}
const src = ['DEFS', 'ORDER', 'RACE_ICON', 'RACES'].map(grab).join('\n') + '\n;({DEFS, ORDER, RACE_ICON, RACES})';
const g = vm.runInNewContext(src, {});

// The prototype has no RACES entry for people (units without race); its colour here is new, for the port.
const races = [{id:'people', name:'Люди', chip:'Люди', many:'людей', col:'#3a7bd5', icon:g.RACE_ICON.people}]
  .concat(Object.entries(g.RACES).map(([id, r]) => ({id, name:r.name, chip:r.chip || r.name, many:r.many, col:r.col, icon:g.RACE_ICON[id] || ''})));
const units = Object.entries(g.DEFS).map(([id, d]) => Object.assign({id}, d, {race: d.race || 'people'}));
const out = {source: version, order: g.ORDER, races, units};
const root = path.join(__dirname, '..', '..', 'unity', 'Assets', 'BattleSim');
// One race or unit per line keeps diffs readable when a fighter changes.
const lines = a => '[\n  ' + a.map(x => JSON.stringify(x)).join(',\n  ') + '\n ]';
fs.writeFileSync(path.join(root, 'Resources', 'BattleSim', 'game-data.json'),
  `{\n "source": ${JSON.stringify(version)},\n "order": ${JSON.stringify(g.ORDER)},\n "races": ${lines(races)},\n "units": ${lines(units)}\n}\n`);

// Reference sequence of battleDice (mulberry32), taken from the prototype's own function.
const diceSrc = html.slice(html.indexOf('\nfunction battleDice(seed)') + 1);
const diceFn = diceSrc.slice(0, diceSrc.indexOf('\n}\n') + 3);
const box = {Math: Object.create(Math), NATIVE_RANDOM: Math.random};
vm.runInNewContext(diceFn + '\nthis.battleDice = battleDice;', box);
const dice = [0, 1, 42, 123456789, 4294967295].map(seed => { box.battleDice(seed); return {seed, values: Array.from({length: 20}, () => box.Math.random())}; });
fs.writeFileSync(path.join(root, 'Tests', 'EditMode', 'dice-reference.json'), JSON.stringify({source: version, dice}, null, 1).replace(/\n\s+(-?[\d.e-]+,?)(?=\n)/g, ' $1') + '\n');
console.log(`exported ${units.length} units, ${races.length} races, ${g.ORDER.length} in ORDER from ${version}`);
