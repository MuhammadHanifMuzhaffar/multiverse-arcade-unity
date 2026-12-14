# PRD — Sky Glider (v2.0)

| Item | Keterangan |
| :-- | :-- |
| PIC | Zidnii |
| Genre | 2D Vertical Platformer |
| Folder eksklusif | `Assets/Games/SkyGlider/` |
| Scene | `Scenes/SkyGlider_Main.unity` (sudah ada, kerangka) |
| Assembly / namespace | `Multiverse.Games.SkyGlider` (asmdef sudah ada) |
| Kamera | Ortografis 2D, hanya bergerak ke atas |
| Target satu sesi | 1–3 menit |
| Turunan dari | `PRD_INITIAL.md` bagian 3.F |

> **Sifat dokumen.** PRD ini adalah *gambaran* game dan kebutuhan minimum agar lolos integrasi. Semua angka bertanda **(saran)** adalah nilai awal yang boleh diubah, dan desain boleh dikembangkan sesuai kreativitas PIC. Yang **wajib** hanya bagian *Aturan Teknis Integrasi* dan *Definition of Done*.

---

## 1. Gambaran Game

Pemain mengendalikan seorang glider kecil yang melompat dari platform ke platform yang melayang di langit. Karakter otomatis memantul saat mendarat, pemain mengatur arah kiri-kanan dan bisa **meluncur (glide)** untuk memperlambat jatuh. Updraft (arus angin naik) melontarkan glider lebih tinggi. Kamera hanya bergerak ke atas; jatuh di bawah layar berarti selesai. Tujuannya mencapai ketinggian setinggi mungkin.

| Pilar desain | Arti untuk pemain |
| :-- | :-- |
| Kontrol sederhana | Dua arah + satu tombol glide |
| Gravitasi dinamis | Glide mengubah rasa jatuh; updraft memberi momen "terbang" |
| Rekor ketinggian | Angka meter yang terus naik memicu "satu kali lagi" |

## 2. Core Loop

| Langkah | Yang terjadi |
| :-- | :-- |
| 1. Mulai | Glider di platform dasar, memantul otomatis |
| 2. Mengarah | Pemain menggeser glider ke platform berikutnya |
| 3. Mengatur jatuh | Tahan glide untuk memperlambat jatuh dan mencapai platform jauh |
| 4. Terlontar | Updraft dan platform pantul memberi lompatan besar |
| 5. Eskalasi | Platform makin jarang dan makin banyak jenis berbahaya |
| 6. Jatuh | Glider keluar dari bawah layar → Game Over → ketinggian & rekor |

## 3. Kontrol (Input Manager lama)

| Tombol | Aksi |
| :-- | :-- |
| A / ← dan D / → | Bergerak ke kiri / kanan |
| Space (tahan) | Glide: memperlambat jatuh, memakai meter glide |
| Esc | Pause |
| Enter / R | Restart saat Game Over |

## 4. Mekanik Inti

| Mekanik | Deskripsi | Nilai awal (saran) |
| :-- | :-- | :-- |
| Pantulan otomatis | Mendarat di platform (dari atas) memicu lompatan | Kecepatan lompat 12 unit/detik |
| Gerak horizontal | Kontrol udara penuh | 7 unit/detik |
| Gravitasi | Gravitasi normal saat jatuh | Gravity scale 3 |
| Glide | Saat jatuh dan tombol ditahan, gravitasi dikurangi | Gravity scale 0,8; kecepatan jatuh maks 2 unit/detik |
| Meter glide | Habis saat glide, terisi saat menyentuh platform | 100; −40/detik; terisi penuh saat mendarat |
| Updraft (booster) | Zona angin yang melontarkan ke atas | Kecepatan naik 22 unit/detik |
| Wrap layar | Keluar dari sisi kiri muncul di sisi kanan, dan sebaliknya | Dihitung dari lebar kamera |
| Batas jatuh | Game Over saat glider di bawah tepi bawah kamera | Dihitung dari posisi kamera, bukan angka tetap |

## 5. Objek Permainan

| Objek | Perilaku | Efek | Catatan visual |
| :-- | :-- | :-- | :-- |
| Glider (pemain) | Memantul, bergerak, meluncur | — | Siluet kecil dengan sayap/kain yang terbentang saat glide |
| Platform awan | Diam | Pantulan normal | Putih kebiruan, bulat |
| Platform bergerak | Bergeser kiri-kanan | Pantulan normal | Warna berbeda dari awan |
| Platform batu rapuh | Hancur setelah satu kali dipijak | Pantulan normal, lalu hilang | Retakan terlihat |
| Platform pantul | Diam | Lompatan 1,8x lebih tinggi | Bentuk pegas/kristal |
| Updraft | Zona transparan | Melontarkan ke atas | Garis angin bergerak naik |
| Bulu/koin (opsional) | Item skor | +10 poin | Kecil, berkilau |

## 6. Progresi & Kesulitan (saran)

| Ketinggian | Jarak vertikal antar platform | Komposisi platform |
| :-- | :-- | :-- |
| 0–100 m | 2,0–2,5 unit | 100% awan |
| 100–300 m | 2,5–3,2 unit | + bergerak (20%) |
| 300–600 m | 3,0–3,8 unit | + rapuh (20%), + updraft sesekali |
| > 600 m | 3,5–4,2 unit | Campuran semua jenis |

> Pastikan jarak antar platform **selalu bisa dicapai** dengan lompatan normal (tanpa glide). Hitung dari tinggi lompatan maksimum.

## 7. Skor, Rekor & Kondisi Akhir

| Item | Aturan |
| :-- | :-- |
| Skor | Ketinggian maksimum (m) (+ bulu/koin bila dipakai) |
| Kalah | Glider jatuh di bawah tepi bawah kamera |
| Menang | Tidak ada (endless); targetnya rekor |
| Rekor | `PlayerPrefs["SkyGlider.BestAltitude"]` |
| Layar Game Over | Ketinggian, rekor ("NEW RECORD"), tombol Restart & Back to Hub |

## 8. State Game

| State | Masuk saat | Perilaku |
| :-- | :-- | :-- |
| Ready | Scene dimuat / Restart | Glider memantul di platform dasar, teks petunjuk singkat |
| Playing | Pemain mulai bergerak | Kamera mengikuti ketinggian tertinggi, platform di-spawn di atas |
| Paused | Tekan Esc | `Time.timeScale = 0`, audio dijeda, panel pause tampil |
| GameOver | Jatuh di bawah kamera | Kontrol mati, panel hasil tampil, rekor disimpan |

## 9. UI / HUD (referensi 1920x1080)

| Elemen | Posisi (anchor) | Isi |
| :-- | :-- | :-- |
| Ketinggian | Kiri atas | `Alt 245 m` |
| Rekor | Kiri atas, di bawah ketinggian | `Best 512 m` |
| Meter glide | Kanan atas atau dekat karakter | Bar kecil |
| Penanda rekor | Garis horizontal di dunia | Muncul di ketinggian rekor sebelumnya |
| Panel pause | Tengah | Resume, Restart, Back to Hub |
| Panel Game Over | Tengah | Ketinggian, rekor, Restart, Back to Hub |

## 10. Arahan Visual & Audio

| Aspek | Arahan |
| :-- | :-- |
| Palet | Latar abu kebiruan terang `#E4ECEF`, permukaan `#CFDCE2`, aksen biru baja `#2F6E9E`, teks `#1F2F3A` |
| Gaya | Langit sci-fi minimalis, bentuk bersih; tanpa skybox atau sprite UI bawaan Unity |
| Latar | Lapisan awan/bangunan melayang dengan efek *parallax*; warna latar bergeser per zona ketinggian (warna datar per zona) |
| Efek | Partikel angin di updraft, debu saat platform rapuh hancur, jejak kecil saat glide |

| Aset | Wajib/Opsional | Saran |
| :-- | :-- | :-- |
| Sprite glider (+ pose glide) | Wajib | Gambar sendiri atau CC0 berlisensi tercatat; ≤ 1024 px |
| Sprite 4 jenis platform + updraft | Wajib | Satu sprite sheet kecil |
| Musik ambient ringan (loop) | Wajib | `.ogg`/`.mp3` |
| SFX pantul, glide, updraft, platform hancur, jatuh | Wajib | `.ogg`/`.mp3` |
| Font UI bersih/modern | Disarankan | Font berlisensi bebas (mis. OFL), simpan di folder game |

## 11. Catatan dari Kode Kerangka (`SkyGliderManager.cs`)

| Temuan | Saran |
| :-- | :-- |
| `TriggerBoostPad()` hanya mencetak log | Terapkan kecepatan ke Rigidbody2D glider |
| Rekor ketinggian belum disimpan | Simpan dengan prefix `SkyGlider.` |
| Batas jatuh relatif terhadap rekor (`maxFallDistanceAllowed = 12`), bukan terhadap kamera | Samakan dengan tepi bawah kamera agar konsisten dengan PRD |
| Semua UI diperbarui setiap frame | Perbarui teks hanya saat angka meter berubah |
| Belum ada glider, platform, maupun spawner | Tambah komponen terpisah, mis. `GliderController`, `PlatformSpawner`, `Platform` |

## 12. Aturan Teknis Integrasi (WAJIB)

| Aturan | Rincian |
| :-- | :-- |
| Folder | Semua file game hanya di `Assets/Games/SkyGlider/` (+ `.meta`) |
| Input | Input Manager lama; jangan ganti ke Input System |
| Kamera & audio | Tepat 1 Main Camera + 1 AudioListener di scene |
| Canvas | Canvas Scaler: Scale With Screen Size, 1920x1080, Match 0,5; cek tampilan di 1366x768 |
| Batas layar | Hitung wrap dan batas jatuh dari ukuran kamera ortografis, agar aman di semua rasio layar |
| Back to Hub | Tombol memakai komponen `ReturnToHub` (sudah ada di scene kerangka) |
| Warna tombol | Image tombol harus **putih**; warna diatur di ColorBlock (perbaiki warning validator **SCN-010**) |
| State global | Kembalikan `Time.timeScale`, `AudioListener.pause`, dan kursor setelah pause/keluar |
| Fisika | Atur gravitasi lewat `gravityScale` Rigidbody2D milik glider, **jangan** ubah `Physics2D.gravity` global |
| PlayerPrefs | Semua key ber-prefix `SkyGlider.` |
| Aset | 100% unik, tidak memakai aset game lain; catat sumber & lisensi di `README_ASSET_MANIFEST.md` |
| Batas aset | Tekstur ≤ 1024 px (≤ 2048 untuk latar besar), audio `.ogg`/`.mp3` |
| Paket | Butuh paket baru (TextMeshPro, 2D tools, dll.)? Minta Integrator; jangan import TMP Essentials |
| Performa | Gunakan pooling untuk platform; nonaktifkan platform yang sudah jauh di bawah kamera |
| Git | Branch `game/<nama>`; `git add` hanya folder sendiri; PR ke `main` |

## 13. Definition of Done

- [ ] Glider memantul otomatis, bergerak kiri-kanan, dan wrap di tepi layar
- [ ] Glide memperlambat jatuh dan memakai meter yang terisi saat mendarat
- [ ] Minimal 3 jenis platform + updraft bekerja
- [ ] Kamera hanya naik; jatuh di bawah layar = Game Over
- [ ] Kesulitan naik seiring ketinggian, platform selalu bisa dicapai
- [ ] Rekor tersimpan dan tampil kembali
- [ ] Pause berfungsi dan memulihkan `timeScale`/audio
- [ ] Musik + minimal 4 SFX terpasang
- [ ] `Tools > Multiverse > Validate Project`: **0 error** (termasuk SCN-010 sudah diperbaiki)
- [ ] Alur MainMenu → Sky Glider → Back to Hub tanpa error Console
- [ ] Manifest aset terisi lengkap

## 14. Rencana Sprint

| Sprint | Target | Hasil yang dikumpulkan |
| :-- | :-- | :-- |
| 1 — Core Gameplay | Glider, pantulan, glide, platform, kamera, Game Over | Bisa dimainkan dengan bentuk sederhana |
| 2 — Visual & Audio | Sprite, parallax, partikel angin, musik, SFX, font | Tampilan dan suara khas Sky Glider |
| 3 — Integrasi | Uji Hub ↔ game, resolusi 1366x768, validator 0 error | PR ke `main` |
| 4 — Rilis | Perbaikan bug, rekor, polish | Masuk build final |

## 15. Ide Pengembangan (opsional)

| Ide | Keterangan |
| :-- | :-- |
| Angin samping | Zona yang mendorong glider ke kiri/kanan |
| Zona ketinggian bertema | Awan → stratosfer → orbit, dengan warna dan musik berbeda |
| Musuh ringan | Burung/drone yang harus dihindari |

> Referensi implementasi di repo yang sama: `Assets/Games/DragonHunter/README_DRAGON_HUNTER.md` (contoh struktur skrip, HUD, audio, dan test).
