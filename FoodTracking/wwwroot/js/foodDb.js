window.foodDb = (() => {
  const DB_NAME = 'foodTracking';
  const DB_VERSION = 1;
  let dbPromise = null;

  function open() {
    if (dbPromise) return dbPromise;
    dbPromise = new Promise((resolve, reject) => {
      const req = indexedDB.open(DB_NAME, DB_VERSION);
      req.onupgradeneeded = e => {
        const db = e.target.result;
        if (!db.objectStoreNames.contains('profiles')) db.createObjectStore('profiles', { keyPath: 'id' });
        if (!db.objectStoreNames.contains('entries'))  db.createObjectStore('entries',  { keyPath: ['profileId', 'date'] });
        if (!db.objectStoreNames.contains('settings')) db.createObjectStore('settings', { keyPath: 'name' });
      };
      req.onsuccess = e => resolve(e.target.result);
      req.onerror   = e => reject(e.target.error);
    });
    return dbPromise;
  }

  async function tx(store, mode) {
    const db = await open();
    return db.transaction(store, mode).objectStore(store);
  }

  async function getJson(store, key) {
    const s = await tx(store, 'readonly');
    return new Promise((res, rej) => {
      const r = s.get(key);
      r.onsuccess = () => res(r.result ? JSON.stringify(r.result) : null);
      r.onerror = () => rej(r.error);
    });
  }

  async function getAllJson(store) {
    const s = await tx(store, 'readonly');
    return new Promise((res, rej) => {
      const r = s.getAll();
      r.onsuccess = () => res(JSON.stringify(r.result));
      r.onerror = () => rej(r.error);
    });
  }

  async function putJson(store, json) {
    const obj = JSON.parse(json);
    const s = await tx(store, 'readwrite');
    return new Promise((res, rej) => {
      const r = s.put(obj);
      r.onsuccess = () => res();
      r.onerror = () => rej(r.error);
    });
  }

  async function del(store, key) {
    const s = await tx(store, 'readwrite');
    return new Promise((res, rej) => {
      const r = s.delete(key);
      r.onsuccess = () => res();
      r.onerror = () => rej(r.error);
    });
  }

  return { getJson, getAllJson, putJson, del };
})();
