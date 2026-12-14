# PRD — Cozy Fruit Catcher (v2.0)

| Item | Keterangan |
| :-- | :-- |
| PIC | Azizah |
| Genre | 2D Physics Casual |
| Folder eksklusif | `Assets/Games/CozyFruitCatcher/` |
| Scene | `Scenes/CozyFruitCatcher_Main.unity` (sudah ada, kerangka) |
| Assembly / namespace | `Multiverse.Games.CozyFruitCatcher` (asmdef sudah ada) |
| Kamera | Ortografis 2D |
| Target satu sesi | 1–3 menit |
| Turunan dari | `PRD_INITIAL.md` bagian 3.D |

> **Sifat dokumen.** PRD ini adalah *gambaran* game dan kebutuhan minimum agar lolos integrasi. Semua angka bertanda **(saran)** adalah nilai awal yang boleh diubah, dan desain boleh dikembangkan sesuai kreativitas PIC. Yang **wajib** hanya bagian *Aturan Teknis Integrasi* dan *Definition of Done*.

---

## 1. Gambaran Game

Pemain menggeser keranjang lucu di bagian bawah layar untuk menangkap buah yang berjatuhan. Menangkap buah berturut-turut membangun combo yang melipatgandakan skor. Buah yang jatuh ke tanah mengurangi nyawa, dan menangkap bom langsung mengakhiri permainan. Suasananya santai, hangat, dan ceria.

| Pilar desain | Arti untuk pemain |
| :-- | :-- |
| Santai tapi menantang | Mudah dipahami dalam 5 detik, makin lama makin cepat |
| Combo memuaskan | Suara dan efek makin meriah seiring streak |
| Hangat dan imut | Warna pastel, bentuk bulat, keranjang berekspresi |

## 2. Core Loop

| Langkah | Yang terjadi |
| :-- | :-- |
| 1. Mulai | Keranjang di tengah, buah mulai berjatuhan perlahan |
| 2. Menangkap | Geser keranjang ke bawah buah |
| 3. Combo | Tangkapan beruntun menaikkan multiplier |
| 4. Risiko | Hindari bom; buah yang terlewat mengurangi nyawa dan memutus combo |
| 5. Eskalasi | Buah jatuh makin cepat dan makin sering, bom makin banyak |
| 6. Selesai | Nyawa habis atau tangkap bom → Game Over → skor & rekor |

## 3. Kontrol (Input Manager lama)

| Tombol | Aksi |
| :-- | :-- |
| A / ← dan D / → | Geser keranjang |
| Mouse (opsional) | Keranjang mengikuti posisi X kursor |
| Esc | Pause |
| Enter / R | Restart saat Game Over |

## 4. Mekanik Inti

| Mekanik | Deskripsi | Nilai awal (saran) |
| :-- | :-- | :-- |
| Gerak keranjang | Bergerak horizontal, dibatasi tepi layar | 9 unit/detik, sedikit akselerasi agar terasa halus |
| Jatuhnya buah | Memakai Rigidbody2D (gravitasi) | Gravity scale 0,6 → 1,6 seiring waktu |
| Deteksi tangkap | Collider trigger di mulut keranjang | Hanya dari atas (buah menyentuh dari samping tidak dihitung) |
| Deteksi terlewat | Trigger di bawah layar | Buah (bukan bom) yang lewat = −1 nyawa |
| Nyawa | Jumlah kesalahan yang diizinkan | 3 (maksimal 3) |
| Combo | Streak tangkapan beruntun | Multiplier +0,2 setiap 5 tangkapan (sudah ada di kerangka) |
| Bom | Ditangkap = Game Over; dibiarkan jatuh = aman | Peluang 5% → 15% |
| Hati (opsional) | Item langka, +1 nyawa (maks 3) | Peluang 2% |

## 5. Objek Permainan

| Objek | Poin dasar | Perilaku | Catatan visual |
| :-- | :-- | :-- | :-- |
| Apel | 10 | Jatuh normal | Merah lembut, bulat |
| Jeruk | 15 | Jatuh normal | Oranye pastel |
| Anggur | 20 | Lebih kecil dan sedikit lebih cepat | Ungu muda |
| Buah bintang (langka) | 50 | Bergoyang ke kiri-kanan saat jatuh | Kuning keemasan, berkilau |
| Bom | — | Ditangkap = Game Over | Bulat gelap dengan sumbu menyala; harus jelas beda dari buah |
| Hati (opsional) | — | +1 nyawa | Merah muda |
| Keranjang | — | Dikendalikan pemain | Wajah imut: senang saat menangkap, kaget saat terlewat |

## 6. Progresi & Kesulitan (saran)

| Waktu | Jeda spawn | Gravity scale | Peluang bom |
| :-- | :-- | :-- | :-- |
| 0–30 detik | 1,0 detik | 0,6 | 5% |
| 30–60 detik | 0,8 detik | 0,9 | 8% |
| 60–120 detik | 0,6 detik | 1,2 | 11% |
| > 120 detik | 0,4 detik | 1,6 | 15% |

> Jangan munculkan dua bom berurutan di posisi yang sama, dan beri jarak spawn yang masih mungkin dikejar keranjang.

## 7. Skor, Rekor & Kondisi Akhir

| Item | Aturan |
| :-- | :-- |
| Skor per tangkapan | `poin dasar × multiplier combo` (dibulatkan) |
| Combo putus | Saat buah terlewat (bom yang dibiarkan jatuh tidak memutus combo) |
| Kalah | Nyawa = 0, atau menangkap bom |
| Menang | Tidak ada (endless); targetnya rekor |
| Rekor | `PlayerPrefs["CozyFruitCatcher.BestScore"]` (dan opsional `["CozyFruitCatcher.BestCombo"]`) |
| Layar Game Over | Skor, combo tertinggi, rekor ("NEW RECORD"), tombol Restart & Back to Hub |

## 8. State Game

| State | Masuk saat | Perilaku |
| :-- | :-- | :-- |
| Ready | Scene dimuat / Restart | Teks "Ready?" singkat, keranjang bisa digerakkan |
| Playing | Setelah Ready | Spawn buah aktif, kesulitan naik |
| Paused | Tekan Esc | `Time.timeScale = 0`, audio dijeda, panel pause tampil |
| GameOver | Nyawa habis / bom | Spawn berhenti, buah tersisa dibersihkan, panel hasil tampil |

## 9. UI / HUD (referensi 1920x1080)

| Elemen | Posisi (anchor) | Isi |
| :-- | :-- | :-- |
| Skor | Kiri atas | `Score 1250` |
| Nyawa | Kanan atas | 3 ikon hati (bukan teks) |
| Combo | Tengah atas | `Combo 7  x1.2` — tampil hanya saat streak ≥ 2 |
| Rekor | Kiri atas, di bawah skor | `Best 3400` |
| Teks pop-up | Di atas keranjang | `+15` saat menangkap |
| Panel pause | Tengah | Resume, Restart, Back to Hub |
| Panel Game Over | Tengah | Skor, combo tertinggi, rekor, Restart, Back to Hub |

## 10. Arahan Visual & Audio

| Aspek | Arahan |
| :-- | :-- |
| Palet | Latar krem `#F7EFE4`, permukaan `#EADCCB`, aksen persik/salem `#E07B72`, teks cokelat tua `#3B2F2A` |
| Gaya | Sprite 2D pastel, garis tepi lembut, sudut membulat; tanpa sprite UI bawaan Unity |
| Latar | Kebun/dapur sederhana, satu warna datar per lapisan (tanpa gradien generik) |
| Efek | Partikel "pop" saat menangkap, keranjang sedikit memantul (*squash*), layar bergetar kecil saat bom |

| Aset | Wajib/Opsional | Saran |
| :-- | :-- | :-- |
| Sprite keranjang (+ ekspresi) | Wajib | Gambar sendiri atau CC0 berlisensi tercatat; ≤ 1024 px |
| Sprite 4 buah + bom | Wajib | Satu sprite sheet kecil |
| Musik lofi santai (loop) | Wajib | `.ogg`/`.mp3` |
| SFX tangkap (pop), terlewat, bom, combo naik | Wajib | Pitch SFX tangkap bisa naik mengikuti combo |
| Font UI bulat | Disarankan | Font berlisensi bebas (mis. OFL), simpan di folder game |

## 11. Catatan dari Kode Kerangka (`FruitCatcherManager.cs`)

| Temuan | Saran |
| :-- | :-- |
| Teks combo menampilkan `x1.0` pada streak 2–4 (multiplier baru naik di streak 5) | Tampilkan jumlah streak dan multiplier terpisah, mis. `Combo 3  x1.0` |
| `Debug.Log` di setiap tangkapan | Hapus atau batasi ke mode editor |
| Belum ada keranjang, spawner, buah, maupun trigger | Tambah komponen terpisah, mis. `BasketController`, `FruitSpawner`, `FallingItem` |
| Rekor belum disimpan | Simpan dengan prefix `CozyFruitCatcher.` |

## 12. Aturan Teknis Integrasi (WAJIB)

| Aturan | Rincian |
| :-- | :-- |
| Folder | Semua file game hanya di `Assets/Games/CozyFruitCatcher/` (+ `.meta`) |
| Input | Input Manager lama; jangan ganti ke Input System |
| Kamera & audio | Tepat 1 Main Camera + 1 AudioListener di scene |
| Canvas | Canvas Scaler: Scale With Screen Size, 1920x1080, Match 0,5; cek tampilan di 1366x768 |
| Batas layar | Hitung batas gerak keranjang dari ukuran kamera ortografis (bukan angka tetap), agar aman di semua rasio layar |
| Back to Hub | Tombol memakai komponen `ReturnToHub` (sudah ada di scene kerangka) |
| Warna tombol | Image tombol harus **putih**; warna diatur di ColorBlock (perbaiki warning validator **SCN-010**) |
| State global | Kembalikan `Time.timeScale`, `AudioListener.pause`, dan kursor setelah pause/keluar |
| PlayerPrefs | Semua key ber-prefix `CozyFruitCatcher.` |
| Aset | 100% unik, tidak memakai aset game lain; catat sumber & lisensi di `README_ASSET_MANIFEST.md` |
| Batas aset | Tekstur ≤ 1024 px (≤ 2048 untuk latar besar), audio `.ogg`/`.mp3` |
| Paket | Butuh paket baru (TextMeshPro, 2D Sprite tools, dll.)? Minta Integrator; jangan import TMP Essentials |
| Performa | Gunakan pooling untuk buah; hindari membuat string di `Update` |
| Git | Branch `game/<nama>`; `git add` hanya folder sendiri; PR ke `main` |

## 13. Definition of Done

- [ ] Keranjang bergerak halus dan tidak keluar layar di resolusi mana pun
- [ ] 4 jenis buah + bom muncul dengan poin dan perilaku berbeda
- [ ] Combo dan multiplier bekerja, teks combo benar
- [ ] Buah terlewat mengurangi nyawa; nyawa 0 atau tangkap bom = Game Over
- [ ] Kesulitan naik seiring waktu
- [ ] Rekor tersimpan dan tampil kembali
- [ ] Pause berfungsi dan memulihkan `timeScale`/audio
- [ ] Musik + minimal 4 SFX terpasang
- [ ] `Tools > Multiverse > Validate Project`: **0 error** (termasuk SCN-010 sudah diperbaiki)
- [ ] Alur MainMenu → Cozy Fruit Catcher → Back to Hub tanpa error Console
- [ ] Manifest aset terisi lengkap

## 14. Rencana Sprint

| Sprint | Target | Hasil yang dikumpulkan |
| :-- | :-- | :-- |
| 1 — Core Gameplay | Keranjang, spawner, buah, bom, nyawa, combo, Game Over | Bisa dimainkan dengan bentuk sederhana |
| 2 — Visual & Audio | Sprite pastel, ekspresi keranjang, partikel, musik, SFX, font | Tampilan dan suara khas Cozy |
| 3 — Integrasi | Uji Hub ↔ game, resolusi 1366x768, validator 0 error | PR ke `main` |
| 4 — Rilis | Perbaikan bug, rekor, polish | Masuk build final |

## 15. Ide Pengembangan (opsional)

| Ide | Keterangan |
| :-- | :-- |
| Fever time | Setelah combo 20, semua buah bernilai ganda selama 5 detik |
| Pesanan buah | Target kecil, mis. "tangkap 3 jeruk" untuk bonus |
| Musim | Latar dan jenis buah berganti setiap 60 detik |

> Referensi implementasi di repo yang sama: `Assets/Games/DragonHunter/README_DRAGON_HUNTER.md` (contoh struktur skrip, HUD, audio, dan test).
