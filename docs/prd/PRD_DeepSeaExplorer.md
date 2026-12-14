# PRD — Deep Sea Explorer (v2.0)

| Item | Keterangan |
| :-- | :-- |
| PIC | Kaishan |
| Genre | 2.5D Submarine Survival |
| Folder eksklusif | `Assets/Games/DeepSeaExplorer/` |
| Scene | `Scenes/DeepSeaExplorer_Main.unity` (sudah ada, kerangka) |
| Assembly / namespace | `Multiverse.Games.DeepSeaExplorer` (asmdef sudah ada) |
| Kamera | Perspektif, tampak samping (dunia 3D, gerak di bidang X–Y) |
| Target satu sesi | 2–5 menit |
| Turunan dari | `PRD_INITIAL.md` bagian 3.E |

> **Sifat dokumen.** PRD ini adalah *gambaran* game dan kebutuhan minimum agar lolos integrasi. Semua angka bertanda **(saran)** adalah nilai awal yang boleh diubah, dan desain boleh dikembangkan sesuai kreativitas PIC. Yang **wajib** hanya bagian *Aturan Teknis Integrasi* dan *Definition of Done*.

---

## 1. Gambaran Game

Pemain mengemudikan kapal selam kecil menyelam ke kedalaman laut yang makin gelap. Oksigen terus berkurang, lampu sonar butuh baterai, dan lambung kapal bisa retak terbentur karang atau ranjau. Pemain harus memilih jalur, mengambil tangki oksigen dan baterai, lalu menyelam sedalam mungkin sebelum kehabisan napas.

| Pilar desain | Arti untuk pemain |
| :-- | :-- |
| Tekanan sumber daya | Oksigen selalu berkurang; setiap keputusan terasa penting |
| Gelap yang mencekam | Makin dalam makin gelap; lampu adalah pertahanan |
| Rasa menjelajah | Menemukan harta dan lingkungan baru di tiap kedalaman |

## 2. Core Loop

| Langkah | Yang terjadi |
| :-- | :-- |
| 1. Mulai | Kapal selam di dekat permukaan, semua indikator penuh |
| 2. Menyelam | Pemain mengarahkan kapal ke bawah dan ke samping |
| 3. Mengelola | Ambil tangki O2, baterai, dan kit perbaikan di sepanjang jalan |
| 4. Menghindar | Hindari ranjau, karang tajam, dan makhluk berbahaya |
| 5. Eskalasi | Makin dalam: lebih gelap, oksigen lebih boros, rintangan lebih padat |
| 6. Gagal | Oksigen atau lambung habis → Mission Failed → kedalaman & rekor |

## 3. Kontrol (Input Manager lama)

| Tombol | Aksi |
| :-- | :-- |
| W / ↑ | Naik |
| S / ↓ | Menyelam (turun) |
| A / ← dan D / → | Bergerak ke kiri / kanan |
| Space | Ping sonar: menyorot bahaya dan item di sekitar (memakai baterai) |
| Esc | Pause |
| Enter / R | Restart saat Mission Failed |

## 4. Mekanik Inti

| Mekanik | Deskripsi | Nilai awal (saran) |
| :-- | :-- | :-- |
| Gerak kapal | Bergerak di bidang X–Y dengan sedikit inersia (terasa seperti di air) | 4 unit/detik, redaman 3 |
| Kedalaman | Dihitung dari posisi Y kapal (bukan naik otomatis) | 1 unit = 1 m |
| Oksigen | Berkurang terus, lebih cepat di kedalaman | 100; 2,5/detik + 0,5 per 100 m |
| Baterai | Menyalakan lampu; ping sonar memakai baterai | 100; 1,5/detik + 15 per ping |
| Lampu | Jangkauan lampu sorot tergantung baterai | Baterai 0 = lampu redup minimal (pandangan sangat terbatas) |
| Lambung (hull) | Ketahanan kapal, **terpisah dari oksigen** | 100; karang −15, ranjau −40 |
| Kebal sesaat | Setelah terkena benturan | 1 detik agar tidak terkena berkali-kali |
| Arus laut (opsional) | Zona yang mendorong kapal ke satu arah | Muncul setelah 200 m |

## 5. Objek Permainan

| Objek | Peran | Perilaku | Efek |
| :-- | :-- | :-- | :-- |
| Kapal selam | Dikendalikan pemain | Lampu sorot ke depan, gelembung dari baling-baling | — |
| Tangki oksigen | Item | Melayang perlahan | O2 +30 |
| Baterai | Item | Melayang perlahan | Baterai +25 |
| Kit perbaikan | Item (lebih jarang) | Melayang | Lambung +25 |
| Harta karun | Skor | Diam di dasar/karang | +100 poin |
| Karang tajam | Rintangan statis | Diam | Lambung −15 |
| Ranjau laut | Rintangan | Bergoyang naik-turun pada rantai | Lambung −40, efek ledakan |
| Ubur-ubur (opsional) | Rintangan bergerak | Melayang lambat | Lambung −10, layar sesaat berkedip |

## 6. Progresi & Kesulitan (saran)

| Kedalaman | Cahaya lingkungan | Rintangan dominan | Kepadatan item |
| :-- | :-- | :-- | :-- |
| 0–100 m | Biru terang | Karang jarang | Banyak |
| 100–300 m | Biru tua | Karang + ranjau | Sedang |
| 300–600 m | Teal gelap | Ranjau bergerak + arus | Sedikit |
| > 600 m | Hampir gelap total | Semua jenis, lebih rapat | Sangat sedikit |

> Level bisa dibuat dari potongan (*chunk*) vertikal yang di-spawn bergantian di bawah kapal, agar penyelaman terasa tanpa akhir.

## 7. Skor, Rekor & Kondisi Akhir

| Item | Aturan |
| :-- | :-- |
| Skor | Kedalaman maksimum (m) + poin harta |
| Kalah | Oksigen = 0 atau lambung = 0 (pesan alasan berbeda) |
| Menang | Tidak ada (endless); opsional: pesan pencapaian tiap 100 m |
| Rekor | `PlayerPrefs["DeepSeaExplorer.BestDepth"]` dan `["DeepSeaExplorer.BestScore"]` |
| Layar Mission Failed | Alasan gagal, kedalaman, harta, rekor ("NEW RECORD"), tombol Restart & Back to Hub |

## 8. State Game

| State | Masuk saat | Perilaku |
| :-- | :-- | :-- |
| Ready | Scene dimuat / Restart | Kapal di permukaan, teks petunjuk singkat |
| Diving | Pemain mulai bergerak | Oksigen dan baterai berkurang, chunk level di-spawn |
| Paused | Tekan Esc | `Time.timeScale = 0`, audio dijeda, panel pause tampil |
| Failed | O2 atau lambung habis | Kontrol mati, panel hasil tampil, rekor disimpan |

## 9. UI / HUD (referensi 1920x1080)

| Elemen | Posisi (anchor) | Isi |
| :-- | :-- | :-- |
| Bar oksigen | Kiri atas | Bar + angka; berkedip merah saat < 25% |
| Bar baterai | Kiri atas, di bawah oksigen | Bar + angka |
| Bar lambung | Kiri atas, di bawah baterai | Bar + angka |
| Kedalaman | Kanan atas | `Depth 245 m` |
| Rekor | Kanan atas, di bawah kedalaman | `Best 512 m` |
| Peringatan | Tengah atas | `LOW OXYGEN`, `HULL DAMAGED` |
| Panel pause | Tengah | Resume, Restart, Back to Hub |
| Panel Mission Failed | Tengah | Alasan, kedalaman, harta, rekor, Restart, Back to Hub |

## 10. Arahan Visual & Audio

| Aspek | Arahan |
| :-- | :-- |
| Palet | Latar biru-hijau tua `#07202B`, permukaan `#0E3342`, aksen teal `#3FB6A8`, teks `#DCEEEA` |
| Kedalaman | Warna fog dan latar kamera berganti bertahap per zona kedalaman (warna datar per zona, bukan gradien generik) |
| Pencahayaan | Lampu sorot (*spot light*) dari kapal; vignette gelap di tepi layar |
| Efek | Partikel gelembung, debu laut melayang, kilatan ledakan ranjau |

| Aset | Wajib/Opsional | Saran |
| :-- | :-- | :-- |
| Model kapal selam | Wajib | Low-poly (< 10.000 tris) |
| Model karang, ranjau, item | Wajib | Bentuk sederhana dengan material sendiri |
| Ambient bawah laut (loop) | Wajib | `.ogg`/`.mp3` |
| SFX sonar ping, ambil item, benturan, ledakan, alarm oksigen | Wajib | `.ogg`/`.mp3` |
| Font UI bergaya instrumen/HUD | Disarankan | Font berlisensi bebas (mis. OFL), simpan di folder game |

## 11. Catatan dari Kode Kerangka (`DeepSeaExplorerManager.cs`)

| Temuan | Saran |
| :-- | :-- |
| Baterai habis tidak berdampak apa pun | Hubungkan ke jangkauan lampu dan ping sonar |
| Kedalaman naik otomatis tanpa input pemain | Hitung dari posisi Y kapal yang dikendalikan pemain |
| Pesan "lambung retak" mengurangi variabel oksigen | Buat stat lambung (hull) terpisah |
| Semua UI diperbarui setiap frame | Perbarui teks hanya saat angka berubah |
| Rekor belum disimpan | Simpan dengan prefix `DeepSeaExplorer.` |

## 12. Aturan Teknis Integrasi (WAJIB)

| Aturan | Rincian |
| :-- | :-- |
| Folder | Semua file game hanya di `Assets/Games/DeepSeaExplorer/` (+ `.meta`) |
| Input | Input Manager lama; jangan ganti ke Input System |
| Kamera & audio | Tepat 1 Main Camera + 1 AudioListener di scene |
| Canvas | Canvas Scaler: Scale With Screen Size, 1920x1080, Match 0,5; cek tampilan di 1366x768 |
| Back to Hub | Tombol memakai komponen `ReturnToHub` (sudah ada di scene kerangka) |
| Warna tombol | Image tombol harus **putih**; warna diatur di ColorBlock (perbaiki warning validator **SCN-010**) |
| State global | Kembalikan `Time.timeScale`, `AudioListener.pause`, dan kursor setelah pause/keluar |
| Pengaturan render | Fog/ambient hanya diatur di scene sendiri (`RenderSettings` per scene), jangan ubah Project Settings |
| PlayerPrefs | Semua key ber-prefix `DeepSeaExplorer.` |
| Aset | 100% unik, tidak memakai aset game lain; catat sumber & lisensi di `README_ASSET_MANIFEST.md` |
| Batas aset | Tekstur ≤ 1024 px (≤ 2048 untuk latar besar), model < 10.000 tris, audio `.ogg`/`.mp3` |
| Paket | Butuh paket baru (Post Processing untuk vignette, TextMeshPro, dll.)? Minta Integrator |
| Performa | Gunakan pooling untuk chunk level dan item; hapus chunk yang sudah jauh di atas |
| Git | Branch `game/<nama>`; `git add` hanya folder sendiri; PR ke `main` |

## 13. Definition of Done

- [ ] Kapal selam bergerak bebas di bidang X–Y dengan rasa "di dalam air"
- [ ] Kedalaman dihitung dari posisi kapal
- [ ] Oksigen, baterai, dan lambung bekerja terpisah dan saling berdampak sesuai desain
- [ ] Item pemulih dan rintangan muncul; level terasa tanpa akhir
- [ ] Lingkungan makin gelap seiring kedalaman
- [ ] Mission Failed menampilkan alasan yang benar; rekor tersimpan
- [ ] Pause berfungsi dan memulihkan `timeScale`/audio
- [ ] Ambient + minimal 4 SFX terpasang
- [ ] `Tools > Multiverse > Validate Project`: **0 error** (termasuk SCN-010 sudah diperbaiki)
- [ ] Alur MainMenu → Deep Sea Explorer → Back to Hub tanpa error Console
- [ ] Manifest aset terisi lengkap

## 14. Rencana Sprint

| Sprint | Target | Hasil yang dikumpulkan |
| :-- | :-- | :-- |
| 1 — Core Gameplay | Gerak kapal, kedalaman, O2/baterai/lambung, item, rintangan, Mission Failed | Bisa dimainkan dengan bentuk sederhana |
| 2 — Visual & Audio | Model, lampu sorot, fog per zona, partikel gelembung, ambient, SFX | Suasana laut dalam terasa |
| 3 — Integrasi | Uji Hub ↔ game, resolusi 1366x768, validator 0 error | PR ke `main` |
| 4 — Rilis | Perbaikan bug, rekor, polish | Masuk build final |

## 15. Ide Pengembangan (opsional)

| Ide | Keterangan |
| :-- | :-- |
| Upgrade antar penyelaman | Harta dipakai untuk menambah kapasitas O2 atau baterai |
| Makhluk raksasa | Bayangan besar yang lewat di kedalaman tertentu sebagai momen dramatis |
| Jurnal temuan | Koleksi jenis makhluk/harta yang pernah ditemukan |

> Referensi implementasi di repo yang sama: `Assets/Games/DragonHunter/README_DRAGON_HUNTER.md` (contoh struktur skrip, HUD, audio, dan test).
