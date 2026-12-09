import { LOGIN_METHOD_FLAGS } from './login-method-flags';

describe('LOGIN_METHOD_FLAGS', () => {
  it('uses one distinct bit per method, biometric included', () => {
    const values = Object.values(LOGIN_METHOD_FLAGS);
    expect(new Set(values).size).toBe(values.length);
    for (const v of values) expect(v & (v - 1)).toBe(0);
    expect(LOGIN_METHOD_FLAGS.Biometric).toBe(64);
    expect(LOGIN_METHOD_FLAGS.EmailLink).toBe(128);
  });

  it('combines into a mask that allows every method', () => {
    const all = Object.values(LOGIN_METHOD_FLAGS).reduce((acc, v) => acc | v, 0);
    expect(all).toBe(255);
  });
});
