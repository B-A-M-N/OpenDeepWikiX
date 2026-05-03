// Check / Inspecti18nIntegrity of translated files
const fs = require('fs');
const path = require('path');

const locales = ['zh', 'en', 'ja', 'ko'];
const messagesDir = path.join(__dirname, '../i18n/messages');

console.log('🔍 Check / Inspecti18nTranslate file...\n');

// Check translation files for each language
locales.forEach(locale => {
  const localeDir = path.join(messagesDir, locale);
  console.log(`📁 ${locale}:`);
  
  if (!fs.existsSync(localeDir)) {
    console.log(`  ❌ Directory does not exist: ${localeDir}`);
    return;
  }
  
  const files = fs.readdirSync(localeDir).filter(f => f.endsWith('.json'));
  files.forEach(file => {
    const filePath = path.join(localeDir, file);
    try {
      const content = JSON.parse(fs.readFileSync(filePath, 'utf8'));
      const keys = Object.keys(content);
      console.log(`  ✅ ${file} (${keys.length} keys)`);
    } catch (err) {
      console.log(`  ❌ ${file} - Parse error: ${err.message}`);
    }
  });
  console.log('');
});

// Check / Inspectrequest.ts
const requestPath = path.join(__dirname, '../i18n/request.ts');
console.log('📄 Check / Inspect request.ts...');
if (fs.existsSync(requestPath)) {
  const content = fs.readFileSync(requestPath, 'utf8');
  const imports = content.match(/await import\(`\.\/messages\/\$\{locale\}\/(.+?)\.json`\)/g);
  if (imports) {
    console.log('  Loaded translation file:');
    imports.forEach(imp => {
      const match = imp.match(/\/([^/]+)\.json/);
      if (match) {
        console.log(`    - ${match[1]}.json`);
      }
    });
  }
  console.log('  ✅ request.ts Exists');
} else {
  console.log('  ❌ request.ts Does not exist');
}

console.log('\n✨ Check completed！');
console.log('\n💡 If translation has not taken effect，Please try：');
console.log('   1. Restart development server: npm run dev');
console.log('   2. Clear browser cache and hard refresh (Ctrl+Shift+R)');
console.log('   3. Delete .next Directory / Catalog / Table of Contents: rm -rf .next');
