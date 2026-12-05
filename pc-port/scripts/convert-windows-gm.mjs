import fs from 'node:fs';
import crypto from 'node:crypto';
const { SoundBankLoader } = await import(new URL('../../work/dls-converter/node_modules/spessasynth_core/dist/index.js', import.meta.url));
const source = process.argv[2] || 'C:/Windows/System32/drivers/gm.dls';
const target = new URL('../content/audio/WindowsGM.sf2', import.meta.url);
const input = fs.readFileSync(source);
const bank = SoundBankLoader.fromArrayBuffer(input.buffer.slice(input.byteOffset, input.byteOffset + input.byteLength), 'gm.dls');
const converted = Buffer.from(await bank.writeSF2());
fs.writeFileSync(target, converted);
const hash = b => crypto.createHash('sha256').update(b).digest('hex');
const record = { source, sourceSha256: hash(input), outputSha256: hash(converted), converter: 'spessasynth_core 4.4.13',
  dependencies: { fflate: '0.8.3', 'stb-vorbis': '0.0.8' }, presets: bank.presets.length, samples: bank.samples.length,
  note: 'Converted locally from this Windows installation. Original sample ownership is unchanged.' };
fs.writeFileSync(new URL('../content/audio/WindowsGM-conversion.json', import.meta.url), JSON.stringify(record, null, 2));
console.log(JSON.stringify({ presets: record.presets, samples: record.samples, bytes: converted.length }));
