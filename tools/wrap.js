// Builds the standalone page from the game body fragment (the same fragment that is published as the Claude artifact).
// Usage: node tools/wrap.js <fragment.html> [out=index.html]
const fs = require('fs');
const [src, out = 'index.html'] = process.argv.slice(2);
if(!src){ console.error('usage: node tools/wrap.js <fragment.html> [out]'); process.exit(1); }
const body = fs.readFileSync(src, 'utf8');
fs.writeFileSync(out, '<!doctype html>\n<html lang="ru">\n<head>\n<meta charset="utf-8">\n<meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover">\n</head>\n<body style="margin:0">\n' + body + '\n</body>\n</html>\n');
console.log('wrote', out);
