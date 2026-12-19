// Código TOTP (RFC 6238) dos usuários de desenvolvimento, para o E2E e para quem entra à mão.
// O segredo vem de E2E_OTP_SECRET ou, se ela não existir, do KEYCLOAK_DEV_OTP_SECRET do .env na raiz.
//   node web/e2e/totp.mjs          -> "<passo> <código>" do intervalo de 30 s atual
//   node web/e2e/totp.mjs --chave  -> chave em base32 para cadastrar num app autenticador
// O Keycloak guarda o segredo como texto e usa os bytes UTF-8 dele como chave HMAC; os apps
// esperam esses mesmos bytes em base32, por isso a conversão.
import { createHmac } from 'node:crypto';
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const PERIOD = 30;
const DIGITS = 6;

function secretFromEnvFile() {
  const envPath = join(dirname(fileURLToPath(import.meta.url)), '..', '..', '.env');
  try {
    const line = readFileSync(envPath, 'utf8').split(/\r?\n/).find(l => l.startsWith('KEYCLOAK_DEV_OTP_SECRET='));
    return line?.slice('KEYCLOAK_DEV_OTP_SECRET='.length).trim();
  } catch {
    return undefined;
  }
}

function base32(bytes) {
  const alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567';
  let bits = 0, value = 0, out = '';
  for (const byte of bytes) {
    value = (value << 8) | byte;
    bits += 8;
    while (bits >= 5) {
      out += alphabet[(value >>> (bits - 5)) & 31];
      bits -= 5;
    }
  }
  if (bits > 0) out += alphabet[(value << (5 - bits)) & 31];
  return out;
}

function totp(key, step) {
  const counter = Buffer.alloc(8);
  counter.writeBigUInt64BE(BigInt(step));
  const mac = createHmac('sha1', key).update(counter).digest();
  const offset = mac[mac.length - 1] & 0x0f;
  const binary = mac.readUInt32BE(offset) & 0x7fffffff;
  return String(binary % 10 ** DIGITS).padStart(DIGITS, '0');
}

const secret = process.env.E2E_OTP_SECRET || secretFromEnvFile();
if (!secret) {
  console.error('Defina E2E_OTP_SECRET ou KEYCLOAK_DEV_OTP_SECRET no .env da raiz.');
  process.exit(1);
}
const key = Buffer.from(secret, 'utf8');

if (process.argv.includes('--chave')) {
  console.log(base32(key));
} else {
  const step = Math.floor(Date.now() / 1000 / PERIOD);
  console.log(`${step} ${totp(key, step)}`);
}
