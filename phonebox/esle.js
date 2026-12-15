// Ordek Live Wallpaper'daki duvar kagidini PhoneBox'a (telefon ekranina) esler. Dock, duvar\ayar.json degisince bunu calistirir.
// Once ilk kare gonderilir (hemen gorunsun), sonra sessiz hareketli WebP. Cevrilenler "onbellek"te durur, ikinci sefer aninda gider.
// Deneme: node esle.js --dene <dosya> <cikti.webp>  (telefona gondermez)
const http = require('http'), net = require('net'), fs = require('fs'), os = require('os'), path = require('path'), crypto = require('crypto'), { spawn, spawnSync } = require('child_process');
const API = 'http://127.0.0.1:8765', AYAR = process.env.ORDEK_AYAR || [path.join(__dirname, '..', 'ayar.json'), path.join(__dirname, '..', 'duvar', 'ayar.json')].find(fs.existsSync) || path.join(__dirname, '..', 'ayar.json'), ONBELLEK = path.join(__dirname, 'onbellek'), SON = path.join(__dirname, 'son.txt'), KAYIT = path.join(__dirname, 'kayit.txt');
const W = 960, H = 540, MAX = 3.8 * 1024 * 1024, ENUZUN = 14;
const CHROME = [process.env.ProgramFiles, process.env['ProgramFiles(x86)'], process.env.LOCALAPPDATA].filter(Boolean).map((p) => path.join(p, 'Google', 'Chrome', 'Application', 'chrome.exe')).find(fs.existsSync);
const bekle = (ms) => new Promise((r) => setTimeout(r, ms));
function kayit(s) { const t = new Date().toLocaleString('tr-TR') + ' ' + s; console.log(t); try { if (fs.existsSync(KAYIT) && fs.statSync(KAYIT).size > 100000) fs.unlinkSync(KAYIT); fs.appendFileSync(KAYIT, t + '\r\n'); } catch { } }

// Sayfa kareleri cozer ve sikistirir. Uzun videoda ilk saniyeler alinir, sigmazsa kare hizi duser.
const sayfa = (video) => `<script>(async()=>{const W=${W},H=${H},MAX=${MAX};
const yolla=(u,b)=>fetch(u,{method:'POST',body:b});
try{
const c=document.createElement('canvas');c.width=W;c.height=H;const x=c.getContext('2d');x.imageSmoothingQuality='high';
const ciz=(k,w,h)=>{const o=Math.max(W/w,H/h);x.drawImage(k,(W-w*o)/2,(H-h*o)/2,w*o,h*o)};
const blob=(t,q)=>new Promise(r=>c.toBlob(r,t,q));
if(!${video}){const i=new Image();i.src='/kaynak';await i.decode();ciz(i,i.naturalWidth,i.naturalHeight);await yolla('/ilk',await blob('image/jpeg',.9));return await yolla('/tek','')}
const v=document.createElement('video');v.muted=true;v.preload='auto';v.src='/kaynak';await new Promise((r,j)=>{v.onloadeddata=r;v.onerror=()=>j(new Error('video acilamadi'))});
const sure=Math.min(v.duration||${ENUZUN},${ENUZUN}),fps=15,kare=[],an=[];
// Video bir kez oynatilir, kareler akarken alinir (tek tek sarmak 4K videoda dakikalar suruyor)
await new Promise((r,j)=>{let sonraki=0,sonAn=-1;const kur=setTimeout(()=>kare.length>5?r():j(new Error('video oynamadi')),sure*4000+15000),bitir=()=>{clearTimeout(kur);r()};
const al=async(_,m)=>{const t=m.mediaTime;if(t<sonAn||t>=sure)return bitir();sonAn=t;if(t>=sonraki-.004){ciz(v,v.videoWidth,v.videoHeight);const ilk=!kare.length;an.push(t);kare.push(await createImageBitmap(c));sonraki=Math.max(sonraki+1/fps,t+.5/fps);if(ilk)blob('image/jpeg',.9).then(b=>yolla('/ilk',b))}v.requestVideoFrameCallback(al)};
v.onended=bitir;v.requestVideoFrameCallback(al);v.play().catch(j)});v.pause();
const top=Math.max(sure,an[an.length-1]+.03),c2=document.createElement('canvas');c2.width=W;c2.height=H;const x2=c2.getContext('2d'),blob2=q=>new Promise(r=>c2.toBlob(r,'image/webp',q));
for(const [atla,q] of [[1,.8],[1,.65],[1,.5],[1,.35],[1,.22],[2,.4],[2,.2],[3,.2],[3,.08]]){
const sec=[];for(let i=0;i<kare.length;i+=atla)sec.push(i);let o=0,on=0;const ad=Math.max(1,Math.floor(sec.length/12));for(let i=0;i<sec.length;i+=ad){x2.drawImage(kare[sec[i]],0,0);o+=(await blob2(q)).size+32;on++}if(o/on*sec.length>MAX*1.02)continue;
const bl=[];let t=0;for(const i of sec){x2.drawImage(kare[i],0,0);const b=await blob2(q);bl.push(b);t+=b.size+32;if(t>=MAX)break}
if(t<MAX){const ms=sec.map((i,n)=>Math.max(20,Math.round(((n+1<sec.length?an[sec[n+1]]:top)-an[i])*1000)));return await yolla('/bitti?q='+q+'&atla='+atla,new Blob([new Uint32Array([bl.length,...bl.map(b=>b.size),...ms]),...bl]))}}
throw new Error('cok buyuk')}catch(e){await yolla('/hata',String(e))}})()</script>`;

const u24 = (n) => Buffer.from([n & 255, (n >> 8) & 255, (n >> 16) & 255]);
const parca = (id, d) => { const h = Buffer.alloc(8); h.write(id, 0, 'latin1'); h.writeUInt32LE(d.length, 4); return Buffer.concat([h, d, Buffer.alloc(d.length & 1)]); };
function birlestir(b) {
  const n = b.readUInt32LE(0), kareler = []; let p = 4 + 8 * n;
  for (let i = 0; i < n; i++) {
    const len = b.readUInt32LE(4 + 4 * i), f = b.subarray(p, p + len), ic = []; p += len;
    for (let o = 12; o + 8 <= f.length;) { const id = f.toString('latin1', o, o + 4), l = f.readUInt32LE(o + 4); if (id === 'VP8 ' || id === 'VP8L' || id === 'ALPH') ic.push(parca(id, f.subarray(o + 8, o + 8 + l))); o += 8 + l + (l & 1); }
    const ms = b.readUInt32LE(4 + 4 * n + 4 * i);
    kareler.push(parca('ANMF', Buffer.concat([u24(0), u24(0), u24(W - 1), u24(H - 1), u24(ms), Buffer.from([2]), ...ic])));
  }
  const g = Buffer.concat([Buffer.from('WEBP'), parca('VP8X', Buffer.concat([Buffer.from([2, 0, 0, 0]), u24(W - 1), u24(H - 1)])), parca('ANIM', Buffer.from([0, 0, 0, 255, 0, 0])), ...kareler]);
  const h = Buffer.alloc(8); h.write('RIFF'); h.writeUInt32LE(g.length, 4); return Buffer.concat([h, g]);
}

// Dosyayi cevirir: { tur, veri }. ilk(jpeg) ilk kare hazir olunca, vazgec() baska duvar kagidi secilince durdurur.
function cevir(kaynak, ilk, vazgec) {
  return new Promise((tamam, olmadi) => {
    if (!CHROME) return olmadi(new Error('Chrome bulunamadi'));
    const prof = fs.mkdtempSync(path.join(os.tmpdir(), 'duvar-esle-')); let cp, bitti = false, jpeg = null, dosya = kaynak;
    const son = (e, v) => {
      if (bitti) return; bitti = true; clearTimeout(zaman); clearInterval(bak); if (cp) spawnSync('taskkill', ['/pid', String(cp.pid), '/t', '/f'], { windowsHide: true }); srv.close(); srv.closeAllConnections && srv.closeAllConnections();
      setTimeout(() => { try { fs.rmSync(prof, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 }); } catch { } e ? olmadi(e) : tamam(v); }, 300);
    };
    const zaman = setTimeout(() => son(new Error('zaman asimi')), 240000), bak = setInterval(() => { if (vazgec()) son(new Error('vazgecildi')); }, 500);
    const video = /\.(mp4|webm|m4v|mov|wmv)$/i.test(kaynak);
    if (/\.html?$/i.test(kaynak)) { // web duvar kagidi: o anki goruntusu
      dosya = path.join(prof, 'sayfa.png'); spawnSync(CHROME, ['--headless=new', '--no-first-run', '--user-data-dir=' + path.join(prof, 'a'), '--allow-file-access-from-files', '--hide-scrollbars', '--virtual-time-budget=4000', `--window-size=${W * 2},${H * 2}`, '--screenshot=' + dosya, require('url').pathToFileURL(kaynak).href], { windowsHide: true, timeout: 40000 });
    }
    const srv = http.createServer((q, r) => {
      if (q.url === '/kaynak') {
        let boy; try { boy = fs.statSync(dosya).size; } catch { r.writeHead(404); return r.end(); }
        const uz = path.extname(dosya).toLowerCase(), tur = { '.webm': 'video/webm', '.gif': 'image/gif', '.png': 'image/png', '.bmp': 'image/bmp', '.webp': 'image/webp' }[uz] || (video ? 'video/mp4' : 'image/jpeg'), m = /bytes=(\d+)-(\d*)/.exec(q.headers.range || ''), a = m ? +m[1] : 0, z = m && m[2] ? Math.min(+m[2], boy - 1) : boy - 1;
        const b = { 'Content-Type': tur, 'Accept-Ranges': 'bytes', 'Content-Length': z - a + 1 }; if (m) b['Content-Range'] = `bytes ${a}-${z}/${boy}`; r.writeHead(m ? 206 : 200, b); return fs.createReadStream(dosya, { start: a, end: z }).on('error', () => r.destroy()).pipe(r);
      }
      if (q.method === 'POST') {
        const a = []; q.on('data', (x) => a.push(x)).on('end', () => {
          r.end(); const b = Buffer.concat(a), u = new URL(q.url, 'http://x');
          try {
            if (u.pathname === '/ilk') { jpeg = b; ilk(b); } else if (u.pathname === '/tek') son(null, { tur: 'image/jpeg', veri: jpeg }); else if (u.pathname === '/bitti') { const v = birlestir(b); kayit(`cevrildi: ${b.readUInt32LE(0)} kare, ${u.search}, ${(v.length / 1048576).toFixed(1)} MB`); son(null, { tur: 'image/webp', veri: v }); } else if (u.pathname === '/hata') son(new Error(b.toString()));
          } catch (e) { son(e); }
        }); return;
      }
      if (q.url !== '/') { r.writeHead(404); return r.end(); }
      r.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' }); r.end(sayfa(video));
    }).listen(0, '127.0.0.1', () => { cp = spawn(CHROME, ['--headless=new', '--no-first-run', '--mute-audio', '--autoplay-policy=no-user-gesture-required', '--disable-background-timer-throttling', '--disable-renderer-backgrounding', '--user-data-dir=' + path.join(prof, 'b'), `http://127.0.0.1:${srv.address().port}/`], { windowsHide: true }); cp.on('error', son); });
  });
}

function hedef() {
  const a = JSON.parse(fs.readFileSync(AYAR, 'utf8').replace(/^﻿/, '')); const f = a.acik !== false && a.video ? a.video : path.join(process.env.APPDATA, 'Microsoft', 'Windows', 'Themes', 'TranscodedWallpaper');
  const s = fs.statSync(f); return { f, k: crypto.createHash('sha1').update(f.toLowerCase() + '|' + s.size + '|' + s.mtimeMs).digest('hex') };
}
const simdiki = () => { try { return hedef().k; } catch { return null; } };
async function gonder(tur, veri) {
  for (let i = 0; ; i++) {
    try {
      const a = await fetch(API + '/api/settings'); await a.arrayBuffer(); const s = a.headers.get('x-config-version'), h = { 'Content-Type': tur }; if (s) h['X-Config-Version'] = s;
      const r = await fetch(API + '/api/settings/wallpaper', { method: 'POST', headers: h, body: veri }); if (r.ok) return; throw new Error('PhoneBox ' + r.status + ' ' + (await r.text()).slice(0, 200));
    } catch (e) { if (i >= 8) throw e; await bekle(i < 2 ? 500 : 10000); } // bilgisayar yeni acildiysa PhoneBox henuz hazir olmayabilir
  }
}

async function calis() {
  fs.mkdirSync(ONBELLEK, { recursive: true });
  for (let tur = 0; tur < 20; tur++) {
    let h; try { h = hedef(); } catch (e) { await bekle(400); try { h = hedef(); } catch (x) { return kayit('duvar kagidi okunamadi: ' + x.message); } }
    let son = ''; try { son = fs.readFileSync(SON, 'utf8'); } catch { } if (son === h.k) return;
    const dosya = path.join(ONBELLEK, h.k + '.bin'), vazgec = () => { const s = simdiki(); return s !== null && s !== h.k; };
    try {
      let v; if (fs.existsSync(dosya)) { const b = fs.readFileSync(dosya); fs.utimesSync(dosya, new Date(), new Date()); v = { tur: b.toString('latin1', 0, 4) === 'RIFF' ? 'image/webp' : 'image/jpeg', veri: b }; }
      else {
        let ilkGitti = Promise.resolve(); v = await cevir(h.f, (j) => { ilkGitti = gonder('image/jpeg', j).then(() => kayit('ilk kare gonderildi: ' + path.basename(h.f)), () => { }); }, vazgec); await ilkGitti;
        fs.writeFileSync(dosya + '.yeni', v.veri); fs.renameSync(dosya + '.yeni', dosya);
        for (const x of fs.readdirSync(ONBELLEK).map((n) => path.join(ONBELLEK, n)).sort((a, b) => fs.statSync(b).mtimeMs - fs.statSync(a).mtimeMs).slice(40)) fs.unlinkSync(x);
      }
      if (vazgec()) continue; await gonder(v.tur, v.veri); fs.writeFileSync(SON, h.k); kayit('eslendi: ' + path.basename(h.f));
    } catch (e) { if (e.message === 'vazgecildi') continue; kayit('olmadi: ' + path.basename(h.f) + ': ' + e.message); if (!vazgec()) return; }
  }
}

if (process.argv[2] === '--dene') cevir(process.argv[3], () => kayit('ilk kare hazir'), () => false).then((v) => { fs.writeFileSync(process.argv[4], v.veri); kayit(v.tur + ' ' + v.veri.length); process.exit(0); }, (e) => { kayit('olmadi: ' + e.message); process.exit(1); });
else { // ayni anda tek kopya: calisan kopya is bitince yeni secimi kendisi gorur
  const kilit = net.createServer().on('error', () => process.exit(0)).listen(47631, '127.0.0.1', () => calis().catch((e) => kayit('hata: ' + e.message)).finally(() => process.exit(0)));
}
