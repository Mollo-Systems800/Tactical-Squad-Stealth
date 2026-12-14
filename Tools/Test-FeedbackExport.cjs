// Runs the shipped form's export handler in an isolated JS context. No browser, network or user data.
const fs = require('node:fs');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const html = fs.readFileSync(process.argv[2] || require('node:path').join(__dirname, '../Release/Kit/Feedback.html'), 'utf8');
const expectedBuild = process.argv[3] || 'v0.1-MVP-rc1';
const script = html.match(/<script>([\s\S]*?)<\/script>/)[1];

async function run(values, valid) {
  let submit, downloaded = 0, exported;
  const status = { textContent: '' };
  const form = { reportValidity: () => valid };
  const document = {
    getElementById: id => id === 'feedback' ? { addEventListener: (type, fn) => { assert.equal(type, 'submit'); submit = fn; } } : status,
    createElement: () => ({ click: () => downloaded++, remove() {} }),
    body: { append() {} }
  };
  const context = vm.createContext({ document, Blob, Date,
    FormData: class { entries() { return Object.entries(values); } },
    URL: { createObjectURL(blob) { exported = blob; return 'blob:isolated-test'; }, revokeObjectURL() {} },
    setTimeout: fn => fn()
  });
  vm.runInContext(script, context, { timeout: 1000 });
  assert.equal(typeof submit, 'function');
  let prevented = false;
  submit({ preventDefault() { prevented = true; }, currentTarget: form });
  assert.equal(prevented, true);
  return { downloaded, record: exported ? JSON.parse(await exported.text()) : null, status: status.textContent };
}

(async () => {
  const fixture = { participant: 'AUTO_FORM_TEST', attempt: 'a'.repeat(32), difficulty: 'Normal', outcome: 'Extracción',
    fairness: '4', blocker: '0', notes: 'Texto con "comillas", ñ y <etiquetas>.' };
  const full = await run(fixture, true);
  assert.equal(full.downloaded, 1);
  assert.equal(full.record.fairness, 4);
  assert.equal(full.record.blocker, 0);
  assert.equal(full.record.notes, fixture.notes);
  assert.equal(full.record.build, expectedBuild);
  assert.ok(!Number.isNaN(Date.parse(full.record.created_utc)));
  assert.ok(full.status.includes('Feedback guardado'));
  const unrated = await run({ ...fixture, fairness: '' }, true);
  assert.equal(unrated.record.fairness, null, 'An omitted rating must never be invented.');
  const invalid = await run(fixture, false);
  assert.equal(invalid.downloaded, 0);
  assert.equal(invalid.record, null);
  console.log('PASS: complete UTF-8 JSON export, optional rating remains null, invalid form exports nothing. No network used.');
})().catch(error => { console.error(error); process.exitCode = 1; });
