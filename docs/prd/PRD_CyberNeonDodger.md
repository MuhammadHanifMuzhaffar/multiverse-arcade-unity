# PRD — Cyber Neon Dodger (v2.0)

| Item | Keterangan |
| :-- | :-- |
| PIC | Novendra (Venator) |
| Genre | 3D Endless Dodger |
| Folder eksklusif | `Assets/Games/CyberNeonDodger/` |
| Scene | `Scenes/CyberNeonDodger_Main.unity` (sudah ada, kerangka) |
| Assembly / namespace | `Multiverse.Games.CyberNeonDodger` (asmdef sudah ada) |
| Kamera | Perspektif, di belakang-atas pemain |
| Target satu sesi | 1–4 menit |
| Turunan dari | `PRD_INITIAL.md` bagian 3.B |

> **Sifat dokumen.** PRD ini adalah *gambaran* game dan kebutuhan minimum agar lolos integrasi. Semua angka bertanda **(saran)** adalah nilai awal yang boleh diubah, dan desain boleh dikembangkan sesuai kreativitas PIC. Yang **wajib** hanya bagian *Aturan Teknis Integrasi* dan *Definition of Done*.

---

## 1. Gambaran Game

Pemain mengendalikan pesawat neon yang melaju di jalur grid bercahaya. Kecepatan terus naik, balok rintangan runtuh dari atas dan menghalangi jalur. Pemain harus berpindah jalur tepat waktu. Satu tabrakan berarti Game Over. Tujuannya menempuh jarak sejauh mungkin.

| Pilar desain | Arti untuk pemain |
| :-- | :-- |
| Kecepatan | Makin lama makin cepat; refleks menjadi kunci |
| Keterbacaan | Rintangan selalu terlihat sebelum berbahaya (ada peringatan) |
| "Satu kali lagi" | Restart instan, rekor jarak selalu terlihat |

## 2. Core Loop

| Langkah | Yang terjadi |
| :-- | :-- |
| 1. Mulai | Hitung mundur singkat, pesawat mulai melaju di jalur tengah |
| 2. Membaca | Penanda peringatan muncul di jalur tempat balok akan runtuh |
| 3. Menghindar | Pemain pindah jalur (atau memakai dash) |
| 4. Hadiah | Jarak bertambah; *near-miss* dan orb energi memberi bonus skor |
| 5. Eskalasi | Kecepatan dan kepadatan rintangan naik |
| 6. Gagal | Tabrakan → Game Over → lihat skor & rekor → Restart / Back to Hub |

## 3. Kontrol (Input Manager lama)

| Tombol | Aksi |
| :-- | :-- |
| A / ← | Pindah satu jalur ke kiri |
| D / → | Pindah satu jalur ke kanan |
| Space | *Phase Dash*: kebal sesaat (opsional, lihat bagian 4) |
| Esc | Pause |
| Enter / R | Restart saat Game Over |

## 4. Mekanik Inti

| Mekanik | Deskripsi | Nilai awal (saran) |
| :-- | :-- | :-- |
| Jalur | Pesawat berpindah antar jalur diskret dengan transisi halus | 3 jalur, jarak antar jalur 3 m, durasi pindah 0,12 detik |
| Kecepatan | Naik bertahap seiring waktu | 15 → 40 m/s, +0,5 m/s per detik (sudah ada di kerangka) |
| Jarak (skor dasar) | Bertambah sesuai kecepatan | 1 poin per meter |
| Balok runtuh | Balok jatuh dari atas ke jalur tertentu; berbahaya setelah menyentuh lantai | Peringatan 0,8 detik sebelum mendarat |
| Gerbang laser | Penghalang yang menutup 1–2 jalur sekaligus | Muncul setelah 300 m |
| Penghalang bergerak | Balok yang bergeser antar jalur | Muncul setelah 800 m |
| Near-miss | Melewati rintangan di jalur sebelah dalam jarak dekat | +25 poin, efek kilat singkat |
| Orb energi | Item pengumpul skor di jalur | +50 poin |
| Perisai (opsional) | Menahan satu tabrakan | Muncul jarang, maksimal 1 aktif |
| Phase Dash (opsional) | Tembus satu rintangan | Kebal 0,4 detik, cooldown 6 detik |

## 5. Objek Permainan

| Objek | Peran | Perilaku | Catatan visual |
| :-- | :-- | :-- | :-- |
| Pesawat pemain | Dikendalikan pemain | Pindah jalur, sedikit miring (*bank*) saat berpindah | Bentuk tajam, garis neon cyan |
| Balok runtuh | Rintangan utama | Jatuh dari ketinggian, lalu diam di jalur | Magenta, sisi menyala |
| Gerbang laser | Rintangan lanjutan | Menutup jalur, tidak bisa dilewati tanpa dash | Garis horizontal berdenyut |
| Penghalang bergerak | Rintangan lanjutan | Bergeser kiri-kanan secara berirama | Warna berbeda dari balok biasa |
| Orb energi | Skor | Diam/berputar di jalur | Bola kecil bercahaya |
| Lantai grid | Lingkungan | Bergulir ke arah pemain | Garis grid cyan di atas hitam kebiruan |

## 6. Progresi & Kesulitan (saran)

| Jarak | Kecepatan kira-kira | Jeda spawn | Rintangan baru |
| :-- | :-- | :-- | :-- |
| 0–300 m | 15–20 m/s | 1,2 detik | Balok runtuh saja |
| 300–800 m | 20–28 m/s | 0,9 detik | + Gerbang laser |
| 800–1.500 m | 28–35 m/s | 0,65 detik | + Penghalang bergerak |
| > 1.500 m | 35–40 m/s | 0,45 detik | Kombinasi pola |

> Pastikan selalu ada **minimal satu jalur yang bisa dilewati** di setiap baris rintangan.

## 7. Skor, Rekor & Kondisi Akhir

| Item | Aturan |
| :-- | :-- |
| Skor | Jarak (m) + bonus near-miss + orb |
| Kalah | Tabrakan dengan rintangan tanpa perisai/dash |
| Menang | Tidak ada (endless); targetnya rekor |
| Rekor | Simpan di `PlayerPrefs["CyberNeonDodger.BestScore"]` dan `["CyberNeonDodger.BestDistance"]` |
| Layar Game Over | Skor, jarak, rekor (tandai "NEW RECORD"), tombol Restart & Back to Hub |

## 8. State Game

| State | Masuk saat | Perilaku |
| :-- | :-- | :-- |
| Ready | Scene dimuat / Restart | Hitung mundur 3-2-1, input jalur sudah aktif |
| Playing | Hitung mundur selesai | Spawn rintangan, kecepatan naik |
| Paused | Tekan Esc | `Time.timeScale = 0`, audio dijeda, panel pause tampil |
| GameOver | Tabrakan | Spawn berhenti, panel hasil tampil, rekor disimpan |

## 9. UI / HUD (referensi 1920x1080)

| Elemen | Posisi (anchor) | Isi |
| :-- | :-- | :-- |
| Jarak | Kiri atas | `1234 m` |
| Skor | Kiri atas, di bawah jarak | Angka skor |
| Rekor | Kanan atas | `BEST 4321 m` |
| Indikator dash/perisai | Kanan bawah | Ikon + cooldown |
| Hitung mundur | Tengah | 3-2-1-GO |
| Panel pause | Tengah | Resume, Restart, Back to Hub |
| Panel Game Over | Tengah | Skor, jarak, rekor, Restart, Back to Hub |

## 10. Arahan Visual & Audio

| Aspek | Arahan |
| :-- | :-- |
| Palet | Latar hitam kebiruan `#0A0C11`, aksen cyan `#19E3D1`, aksen kedua magenta; teks terang `#E6F4F2` |
| Gaya | Wireframe/garis neon, bentuk tajam, tanpa skybox bawaan Unity |
| Efek | Material emisif untuk "glow"; partikel percikan saat tabrakan; garis kecepatan (*speed lines*) |
| Kamera | FOV sedikit melebar seiring kecepatan; guncangan kecil saat near-miss/tabrakan |

| Aset | Wajib/Opsional | Saran |
| :-- | :-- | :-- |
| Model pesawat | Wajib | Low-poly (< 10.000 tris), buatan sendiri atau CC0 berlisensi tercatat |
| Model balok/gerbang | Wajib | Bisa primitif + material emisif |
| Musik synthwave (loop) | Wajib | `.ogg`/`.mp3` |
| SFX pindah jalur, near-miss, orb, tabrakan | Wajib | `.ogg`/`.mp3` |
| Font UI bergaya digital | Disarankan | Font berlisensi bebas (mis. OFL), simpan di folder game |

> Bloom sungguhan butuh paket Post Processing. **Jangan pasang sendiri**; minta ke Integrator. Tanpa paket, glow cukup dari material emisif + warna terang.

## 11. Catatan dari Kode Kerangka (`CyberNeonDodgerManager.cs`)

| Temuan | Saran |
| :-- | :-- |
| Belum ada pemain, rintangan, spawner, maupun deteksi tabrakan | Tambah komponen terpisah, mis. `ShipController`, `ObstacleSpawner`, `Obstacle` |
| Teks jarak dibuat ulang setiap frame (alokasi string) | Perbarui teks hanya saat angka meter berubah |
| `RestartGame()` sudah ada | Pastikan `Time.timeScale` dan state lain direset sebelum reload |
| Rekor belum disimpan | Simpan dengan prefix `CyberNeonDodger.` |

## 12. Aturan Teknis Integrasi (WAJIB)

| Aturan | Rincian |
| :-- | :-- |
| Folder | Semua file game hanya di `Assets/Games/CyberNeonDodger/` (+ `.meta`) |
| Input | Input Manager lama (`Input.GetAxis`, `Input.GetKeyDown`); jangan ganti ke Input System |
| Kamera & audio | Tepat 1 Main Camera + 1 AudioListener di scene |
| Canvas | Canvas Scaler: Scale With Screen Size, 1920x1080, Match 0,5; cek tampilan di 1366x768 |
| Back to Hub | Tombol memakai komponen `ReturnToHub` (sudah ada di scene kerangka) |
| Warna tombol | Image tombol harus **putih**; warna diatur di ColorBlock (perbaiki warning validator **SCN-010**) |
| State global | Kembalikan `Time.timeScale`, `AudioListener.pause`, dan kursor setelah pause/keluar |
| PlayerPrefs | Semua key ber-prefix `CyberNeonDodger.` |
| Aset | 100% unik, tidak memakai aset game lain; catat sumber & lisensi di `README_ASSET_MANIFEST.md` |
| Batas aset | Tekstur ≤ 1024 px (≤ 2048 untuk latar besar), model < 10.000 tris, audio `.ogg`/`.mp3` |
| Paket | Butuh paket baru (Post Processing, TextMeshPro, dll.)? Minta Integrator; jangan import TMP Essentials |
| Performa | Hindari `FindObjectOfType`/membuat string di `Update`; gunakan pooling untuk rintangan |
| Git | Branch `game/<nama>`; `git add` hanya folder sendiri; PR ke `main` |

## 13. Definition of Done

- [ ] Pesawat bisa pindah 3 jalur dengan transisi halus
- [ ] Rintangan muncul dengan peringatan dan selalu menyisakan jalur aman
- [ ] Kecepatan dan kesulitan naik seiring jarak
- [ ] Tabrakan memicu Game Over; panel hasil tampil dengan Restart & Back to Hub
- [ ] Rekor tersimpan dan tampil kembali setelah game dibuka ulang
- [ ] Pause berfungsi dan memulihkan `timeScale`/audio saat Resume atau keluar
- [ ] Musik + minimal 4 SFX terpasang
- [ ] `Tools > Multiverse > Validate Project`: **0 error** (termasuk SCN-010 sudah diperbaiki)
- [ ] Alur MainMenu → Cyber Neon Dodger → Back to Hub tanpa error Console
- [ ] Manifest aset terisi lengkap

## 14. Rencana Sprint

| Sprint | Target | Hasil yang dikumpulkan |
| :-- | :-- | :-- |
| 1 — Core Gameplay | Pesawat, jalur, spawner, tabrakan, skor, Game Over | Bisa dimainkan dengan bentuk primitif |
| 2 — Visual & Audio | Model, material neon, partikel, musik, SFX, font | Tampilan dan suara khas Cyber Neon |
| 3 — Integrasi | Uji Hub ↔ game, resolusi 1366x768, validator 0 error | PR ke `main` |
| 4 — Rilis | Perbaikan bug, rekor, polish | Masuk build final |

## 15. Ide Pengembangan (opsional)

| Ide | Keterangan |
| :-- | :-- |
| Mode warna (cyan ↔ magenta) | Hanya rintangan berwarna berbeda yang berbahaya |
| Musik reaktif | Rintangan muncul mengikuti ketukan musik |
| Zona bonus | Terowongan berisi banyak orb setiap 1.000 m |

> Referensi implementasi di repo yang sama: `Assets/Games/DragonHunter/README_DRAGON_HUNTER.md` (contoh struktur skrip, HUD, audio, dan test).
