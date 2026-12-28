import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdir, readFile, rm, writeFile } from 'node:fs/promises';
import path from 'node:path';
import { startHost } from '../../tools/Host/process.mjs';

test('I18N.1: Host serves offline /i18n/* bundles, strips upstream card-language.js, and exposes window.mcI18n', async () => {
  const host = await startHost({ enginePreview: true });
  try {
    const manifestRes = await fetch(host.url + '/i18n/languages.json');
    assert.equal(manifestRes.status, 200);
    const manifest = await manifestRes.json();
    assert.equal(manifest.default, 'en');
    const codes = manifest.languages.map(l => l.code);
    assert.ok(codes.includes('en'), 'en language listed');
    assert.ok(codes.includes('ru'), 'ru language listed');

    const ru = manifest.languages.find(l => l.code === 'ru');
    for (const [name, url] of Object.entries(ru.files)) {
      const res = await fetch(host.url + url);
      assert.equal(res.status, 200, `ru ${name} file served at ${url}`);
      const json = await res.json();
      assert.equal(json.lang, 'ru', `ru ${name} lang field`);
    }

    const glossary = await (await fetch(host.url + '/i18n/ru/glossary.json')).json();
    assert.equal(glossary.cardTypes['Main Scheme'], 'Основной замысел');
    assert.equal(glossary.cardTypes['Treachery'], 'Напасть');
    assert.equal(glossary.statesAndActions['Encounter'], 'Встреча');
    assert.equal(glossary.stats.THW.name, 'Противодействие');

    const missing = await fetch(host.url + '/i18n/ru/does-not-exist.json', { headers: { Accept: 'text/html' } });
    assert.equal(missing.status, 404, 'missing /i18n file returns 404 rather than SPA index.html');

    const indexHtml = await (await fetch(host.url + '/', { headers: { Accept: 'text/html' } })).text();
    assert.ok(!indexHtml.includes('js/card-language.js'), 'upstream remote card-language.js stripped');

    const bootstrapJs = await (await fetch(host.url + '/local-bootstrap.js')).text();
    assert.ok(bootstrapJs.includes('window.mcI18n'), 'local-bootstrap includes mcI18n runtime');
    assert.ok(bootstrapJs.includes('window.mcCardLang'), 'local-bootstrap includes offline mcCardLang shim');
    assert.ok(bootstrapJs.includes('inspectCard'), 'local-bootstrap includes card inspector overlay');
    assert.ok(bootstrapJs.includes('formatCardText'), 'local-bootstrap includes card text token formatter');
    assert.ok(!bootstrapJs.includes('amazonaws.com'), 'no external S3 URLs in bootstrap');

    // I18N.2: Bilingual /api/library/search finds cards by Russian name, Russian trait, or English name.
    const ruNameRes = await fetch(host.url + '/api/library/search?lang=ru&q=' + encodeURIComponent('Сальто'));
    assert.equal(ruNameRes.status, 200);
    const ruName = await ruNameRes.json();
    assert.ok(ruName.cards.some(c => c.id === '01003' && c.localizedName === 'Сальто назад'), 'Russian card name search matches Backflip');

    const ruTraitRes = await fetch(host.url + '/api/library/search?lang=ru&q=' + encodeURIComponent('Герой по найму'));
    assert.equal(ruTraitRes.status, 200);
    const ruTrait = await ruTraitRes.json();
    assert.ok(ruTrait.cards.some(c => c.id === '01002' && c.localizedName === 'Чёрная Кошка'), 'Russian trait search matches Black Cat');

    const enNameRes = await fetch(host.url + '/api/library/search?lang=ru&q=Spider-Man');
    assert.equal(enNameRes.status, 200);
    const enName = await enNameRes.json();
    assert.ok(enName.cards.some(c => c.id === '01001a' && c.localizedName === 'Человек-паук'), 'English search returns localized Russian name');

    for (const [id, name] of [['03009', 'Щит Капитана Америки'], ['04003', 'Колчан Соколиного Глаза']]) {
      const result = await fetch(host.url + '/api/library/search?lang=ru&q=' + encodeURIComponent(name));
      assert.equal(result.status, 200);
      assert.ok((await result.json()).cards.some(c => c.id === id && c.localizedName === name), name);
    }

    const badLangRes = await fetch(host.url + '/api/library/search?lang=../etc&q=Backflip');
    assert.equal(badLangRes.status, 200);
    const badLang = await badLangRes.json();
    assert.ok(badLang.cards.some(c => c.id === '01003' && c.localizedName === null), 'invalid lang parameter safely falls back to English');

    // I18N.3: RU ui.json & catalog.json cover UI strings, patterns, launcher labels, and all supported catalog entries.
    const uiRu = await (await fetch(host.url + '/i18n/ru/ui.json')).json();
    assert.equal(uiRu.strings['End turn'], 'Завершить ход');
    assert.equal(uiRu.strings['Villain Phase'], 'Фаза злодея');
    assert.equal(uiRu.strings['Shared decks'], 'Общие колоды');
    assert.equal(uiRu.strings['The board'], 'Игровой стол');
    assert.equal(uiRu.strings['Select opening cards to replace, or keep your hand.'], 'Выберите карты для замены (муллиган) или оставьте руку.');
    assert.ok(Object.keys(uiRu.strings).length >= 500, 'ui.json covers broad V2 client UI strings');
    assert.ok(Array.isArray(uiRu.patterns) && uiRu.patterns.length >= 40, 'ui.json includes expanded regex patterns');
    assert.ok(uiRu.patterns.some(p => p.translateCaptures), 'ui.json includes capture-translating patterns');
    assert.equal(uiRu.launcher.startServer, 'Запустить игру');

    const catRu = await (await fetch(host.url + '/i18n/ru/catalog.json')).json();
    assert.ok(Object.keys(catRu.identities).length >= 45, 'all 45 identities translated in catalog.json');
    assert.ok(Object.keys(catRu.scenarios).length >= 41, 'all 41 scenarios translated in catalog.json');
    assert.ok(Object.keys(catRu.campaigns).length >= 7, 'all 7 campaigns translated in catalog.json');
    assert.equal(catRu.identities['spider-man'].name, 'Человек-паук');
    assert.equal(catRu.scenarios['rhino'].name, 'Носорог');
    assert.ok(bootstrapJs.includes('translateDom'), 'local-bootstrap includes safe DOM translator');
    assert.ok(bootstrapJs.includes('data-mc-card-code'), 'local-bootstrap tracks card codes across blob/data URLs');
    assert.ok(bootstrapJs.includes('.clv img'), 'local-bootstrap syncs inspector with Card Library viewer');
    assert.ok(bootstrapJs.includes('mcI18nNav'), 'local-bootstrap injects top navbar language toggle');
    assert.ok(bootstrapJs.includes('wrapMcUpright'), 'local-bootstrap preserves card codes before mcUpright rotation');

    const artJs = await readFile('experiments/wasm/board-ui/art.js', 'utf8');
    assert.ok(artJs.includes('data-mc-card-code'), 'WASM art.js preserves data-mc-card-code before blob URL replacement');

    // I18N.5: Localized card art (/images/cards/ru/<code>.jpg) serves local override when present and falls back to English when missing.
    const ruDir = path.join('assets', 'mvp', 'cards-ru');
    const ruCard = path.join(ruDir, '01001a.jpg');
    const syntheticBytes = Buffer.from('SYNTHETIC-RU-CARD-ART-01001A');
    await mkdir(ruDir, { recursive: true });
    await writeFile(ruCard, syntheticBytes);
    try {
      const hitRes = await fetch(host.url + '/images/cards/ru/01001a.jpg');
      assert.equal(hitRes.status, 200);
      const hitBuf = Buffer.from(await hitRes.arrayBuffer());
      assert.deepEqual(hitBuf, syntheticBytes, 'serves synthetic RU card image when installed');

      const fallbackRes = await fetch(host.url + '/images/cards/ru/01002.jpg');
      assert.equal(fallbackRes.status, 200);
      const fallbackBuf = Buffer.from(await fallbackRes.arrayBuffer());
      const enBuf = await readFile(path.join('assets', 'mvp', 'cards', '01002.jpg'));
      assert.deepEqual(fallbackBuf, enBuf, 'missing RU card transparently falls back to English card art');
    } finally {
      await rm(ruCard, { force: true });
      await rm(ruDir, { recursive: true, force: true });
    }
  } finally {
    await host.stop();
  }
});

test('I18N.4: Russian Core Set, Cycle 1 and Red Skull cover all fields and scheme faces', async () => {
  const packs = ['core', 'gob', 'cap', 'msm', 'thor', 'twc', 'bkw', 'drs', 'hlk', 'trors'];
  const { cards } = JSON.parse(await readFile('content/i18n/ru/cards.json', 'utf8'));
  // The printed Pile It On! follows Piledriver, as in Breakout.cs. The English catalog names Wrecker.
  assert.match(cards['07034'].text, /пока Сваебой в игре/);
  for (const pack of packs) {
    const sources = JSON.parse(await readFile(`content/cards/${pack}.json`, 'utf8'));
    for (const source of sources) {
      const { code } = source;
      const entry = cards[code];
      assert.equal(entry?.enName, source.name, code);
      for (const field of ['name', 'subname', 'traits', 'text', 'flavor', 'back_text', 'back_flavor']) {
        if (!source[field]) continue;
        const label = code + ' ' + field;
        assert.match(entry[field] ?? '', /[А-Яа-яЁё]/u, label);
        for (const token of ['<b>', '<i>', '<hr', '[[', '→']) {
          assert.equal(entry[field].split(token).length, source[field].split(token).length, label + ' ' + token);
        }
      }
      if (source.back_text || source.back_flavor) {
        for (const field of ['text', 'flavor']) {
          assert.equal(entry[field], cards[code + 'b'][field], code + ' B ' + field);
          assert.equal(entry['back_' + field], cards[code + 'a'][field], code + ' A ' + field);
        }
      }
    }
  }
});
