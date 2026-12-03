"""Am thanh TONG HOP (tu sinh bang numpy, khong ban quyen) cho Man 2 + nhac nen Man 2, de co tieng ngay truoc khi ND tai file that.
Chay: python tools/gen_man2_sfx.py
Ghi vao Assets/Audio/Resources/SFX/<ten>.wav va Assets/Audio/Resources/Music/bgm_man2.wav.
KHONG ghi de: ten nao da co file (bat ky duoi .wav/.ogg/.mp3) thi bo qua. Muon thay bang file that tu Freesound/Pixabay:
xoa file .wav cung ten roi tha file moi (cung ten) vao dung thu muc (xem docs/AmThanh_DanhSach.md muc Man 2).
"""
import os, wave
import numpy as np

ROOT = r"d:\nam4-2026-2027\unity-project\chronos\collapse\chronos-collap"
SFX = os.path.join(ROOT, "Assets", "Audio", "Resources", "SFX")
MUS = os.path.join(ROOT, "Assets", "Audio", "Resources", "Music")
SR = 32000
RNG = np.random.default_rng(1918)


def tt(d, sr=SR): return np.arange(int(sr * d)) / sr
def noise(d, sr=SR): return RNG.standard_normal(int(sr * d)).astype(np.float32)
def lp(x, k): return np.convolve(x, np.ones(k) / k, mode="same").astype(np.float32)
def hp(x, k): return x - lp(x, k)
def sine(f, d, sr=SR): return np.sin(2 * np.pi * f * tt(d, sr)).astype(np.float32)
def decay(x, tau, sr=SR): return x * np.exp(-tt(len(x) / sr, sr)[:len(x)] / tau).astype(np.float32)
def sweep(f0, f1, d, sr=SR):
    ph = 2 * np.pi * np.cumsum(np.linspace(f0, f1, int(sr * d))) / sr
    return np.sin(ph).astype(np.float32)


def fade(x, ms=6, sr=SR):
    n = max(1, int(sr * ms / 1000.0))
    x = x.copy()
    x[:n] *= np.linspace(0, 1, n); x[-n:] *= np.linspace(1, 0, n)
    return x


def norm(x, peak=0.8):
    m = float(np.max(np.abs(x))) or 1.0
    return (x / m * peak).astype(np.float32)


def put(x, at, y, sr=SR):
    i = int(at * sr)
    end = min(len(x), i + len(y))
    x[i:end] += y[:end - i]
    return x


def exists(folder, name):
    return any(os.path.exists(os.path.join(folder, name + e)) for e in (".wav", ".ogg", ".mp3"))


def write(folder, name, x, sr=SR):
    if exists(folder, name):
        print("   (bo qua, da co file)", name); return
    os.makedirs(folder, exist_ok=True)
    data = (np.clip(x, -1, 1) * 32000).astype(np.int16)
    with wave.open(os.path.join(folder, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr); w.writeframes(data.tobytes())
    print("   ", name, "%.2fs" % (len(x) / sr))


# ------------------------------------------------------------------ cac tieng
def s_thanh_cong():
    x = np.zeros(int(SR * 0.9), np.float32)
    put(x, 0.0, decay(sine(660, 0.5), 0.18)); put(x, 0.14, decay(sine(880, 0.7), 0.25)); put(x, 0.14, decay(sine(1320, 0.5), 0.1) * 0.4)
    return fade(norm(x, 0.55))


def s_sai():
    x = decay(np.sign(sine(110, 0.4)) * 0.6 + sine(165, 0.4) * 0.4, 0.14)
    return fade(norm(x, 0.5))


def s_bip():       return fade(norm(decay(sine(1000, 0.09), 0.03), 0.5), 3)
def s_bip_sai():   return fade(norm(decay(np.sign(sine(280, 0.3)) * 0.5 + sine(210, 0.3) * 0.5, 0.12), 0.5), 3)


def s_banh_xe_so():
    n = noise(0.05); x = decay(hp(n, 8), 0.008) * 0.8 + decay(sine(1900, 0.05), 0.012) * 0.5
    return fade(norm(x, 0.6), 2)


def s_mo_khoa():
    x = np.zeros(int(SR * 0.5), np.float32)
    put(x, 0.0, decay(hp(noise(0.08), 6), 0.015) + decay(sine(900, 0.08), 0.02) * 0.6)
    put(x, 0.17, decay(hp(noise(0.1), 6), 0.025) + decay(sine(520, 0.1), 0.03) * 0.8 + decay(sine(1480, 0.1), 0.02) * 0.4)
    return fade(norm(x, 0.7))


def s_mo_ruong():
    n = noise(1.1); ct = np.linspace(40, 6, len(n)).astype(int)
    creak = np.zeros_like(n)
    for k in (6, 12, 24): creak += (lp(n, k) - lp(n, k * 3)) * (1 if k == 12 else 0.6)
    creak *= (0.5 + 0.5 * np.sin(np.linspace(0, 9, len(n)) ** 1.2)) * np.hanning(len(n))
    x = creak * 3 + np.pad(decay(sine(70, 0.3), 0.08) * 0.7, (len(n) - int(SR * 0.3), 0))
    return fade(norm(x, 0.7))


def s_go_phim():   return fade(norm(decay(hp(noise(0.06), 10), 0.012) * 0.7 + decay(sine(1400, 0.06), 0.01) * 0.4, 0.55), 2)
def s_giot_mau():  return fade(norm(decay(sweep(820, 280, 0.2), 0.05), 0.6), 3)
def s_bit_bong():  return fade(norm(decay(sine(110, 0.3), 0.07) + decay(lp(noise(0.3), 40), 0.05) * 0.8, 0.7))
def s_dan_bang():  return fade(norm(decay(lp(noise(0.18), 30), 0.04) + decay(sine(180, 0.18), 0.05) * 0.4, 0.6))
def s_kim_roi():   return fade(norm(decay(sine(2400, 0.5), 0.08) + decay(sine(3650, 0.5), 0.05) * 0.5 + decay(sine(5100, 0.5), 0.03) * 0.25, 0.55))


def s_vai_rach():
    n = noise(0.55); env = np.linspace(0.2, 1, len(n)) * np.hanning(len(n)) ** 0.5
    return fade(norm(hp(n, 12) * env * (0.6 + 0.4 * np.sin(np.linspace(0, 70, len(n)))), 0.7))


def s_khi_xi():
    n = noise(1.8); env = np.hanning(len(n)) ** 0.6
    return fade(norm(hp(n, 5) * env, 0.55), 20)


def s_tim_dap():
    x = np.zeros(int(SR * 0.8), np.float32)
    put(x, 0.0, decay(sine(58, 0.3), 0.06) * 1.0 + decay(lp(noise(0.3), 60), 0.04) * 0.3)
    put(x, 0.26, decay(sine(50, 0.3), 0.07) * 0.8)
    return fade(norm(x, 0.85))


def s_tim_ngung():
    x = decay(sine(48, 1.4), 0.35) + decay(lp(noise(1.4), 80), 0.2) * 0.2
    return fade(norm(x, 0.8), 20)


def s_radar_bip():  return fade(norm(decay(sine(1500, 0.12), 0.035) + decay(sine(750, 0.12), 0.05) * 0.4, 0.5), 3)


def s_radar_ping():
    x = decay(sine(880, 1.4), 0.4) + decay(sine(1320, 1.4), 0.25) * 0.3
    echo = np.zeros_like(x); put(echo, 0.28, x * 0.45)[:len(x)]
    return fade(norm(x + echo, 0.6), 10)


def s_radar_nhieu():
    n = noise(0.9); env = np.hanning(len(n)) ** 0.4 * (0.6 + 0.4 * np.sign(np.sin(np.linspace(0, 60, len(n)))))
    return fade(norm(hp(n, 3) * env, 0.5), 10)


def s_kim_ap_suat():
    x = np.zeros(int(SR * 1.3), np.float32)
    for k in range(16): put(x, k * 0.075 * (1 - k * 0.01), decay(hp(noise(0.03), 6), 0.006) * (1 - k / 22) + decay(sine(2000 - k * 20, 0.03), 0.008) * 0.3)
    put(x, 1.1, decay(sine(300, 0.2), 0.06) * 0.5)
    return fade(norm(x, 0.6))


def s_van_xoay():
    base = sweep(420, 740, 1.1) * (0.5 + 0.5 * np.sin(2 * np.pi * 9 * tt(1.1)))
    x = (base * 0.35 + lp(noise(1.1), 10) * 0.4) * np.hanning(int(SR * 1.1))
    return fade(norm(x, 0.55))


def s_nap_bat_ra():
    d = 1.4; x = np.zeros(int(SR * d), np.float32)
    for f, a, tau in ((220, 1.0, 0.45), (347, 0.7, 0.35), (563, 0.5, 0.25), (901, 0.35, 0.18), (1380, 0.25, 0.12)):
        x += decay(sine(f, d), tau) * a
    x += decay(hp(noise(d), 5), 0.03) * 0.8
    return fade(norm(x, 0.8))


def s_dem_nguoc():  return fade(norm(decay(sine(2200, 0.04), 0.009) + decay(hp(noise(0.04), 8), 0.006) * 0.4, 0.5), 1)


def s_no_bom():
    d = 2.6; n = noise(d)
    x = lp(n, 90) * decay(np.ones(len(n), np.float32), 0.7) * 2 + decay(sine(45, d), 0.5) * 1.5 + hp(n, 6) * decay(np.ones(len(n), np.float32), 0.12) * 0.8
    return fade(norm(x, 0.95), 4)


def s_rac_tro():
    n = noise(1.1); env = np.hanning(len(n)) ** 0.7 * (0.6 + 0.4 * RNG.random(len(n)))
    return fade(norm(hp(lp(n, 3), 20) * env, 0.5), 20)


def s_xuyen_thoi_gian():
    d = 4.0; n = noise(d); env = np.sin(np.linspace(0, np.pi, len(n))) ** 2
    sw = sweep(70, 520, d) * env * 0.6
    air = (lp(n, 6) - lp(n, 60)) * env * 3
    shimmer = sweep(900, 2600, d) * env * 0.15
    return fade(norm(sw + air + shimmer, 0.8), 30)


def s_bom_vo_hieu():
    x = np.zeros(int(SR * 1.6), np.float32)
    for k, f in enumerate((660, 880, 1100)): put(x, k * 0.2, decay(sine(f, 0.25), 0.07))
    put(x, 0.7, decay(sine(1320, 0.9), 0.3) * 0.8 + decay(sine(1760, 0.9), 0.2) * 0.3)
    return fade(norm(x, 0.6))


# Chi giu cac tieng RIENG cua Man 2 (Man 1 khong co): ten co tien to m2_ de khong lan sang Man 1.
# Cac tieng cham/bam (bam so, go phim, bam o do min, dan bang, nhet bong, ract tro, dem nguoc...) DUNG LAI file cua Man 1:
# ui_click, cham_giay, dao_rach, ui_mo_can_canh (xem Man2Ui.Sfx trong script Man 2). Cac ham s_bip, s_go_phim... con lai de tham khao.
SFX_BUILDERS = {
    "m2_thanh_cong": s_thanh_cong, "m2_sai": s_sai, "m2_mo_khoa": s_mo_khoa, "m2_mo_ruong": s_mo_ruong, "m2_giot_mau": s_giot_mau,
    "m2_khi_xi": s_khi_xi, "m2_tim_dap": s_tim_dap, "m2_tim_ngung": s_tim_ngung, "m2_radar_ping": s_radar_ping,
    "m2_radar_nhieu": s_radar_nhieu, "m2_kim_ap_suat": s_kim_ap_suat, "m2_van_xoay": s_van_xoay, "m2_nap_bat_ra": s_nap_bat_ra,
    "m2_no_bom": s_no_bom, "m2_bom_vo_hieu": s_bom_vo_hieu, "m2_xuyen_thoi_gian": s_xuyen_thoi_gian,
}


def music_man2():
    """Nhac nen u am boong-ke: drone tram + nhip tho cham, lap lien mach (so chu ky nguyen trong 48 s)."""
    sr, d = 22050, 48.0
    t = tt(d, sr)
    x = np.zeros_like(t)
    for f, a, lfo in ((55.0, 0.5, 1 / 24), (82.5, 0.28, 1 / 16), (110.0, 0.2, 1 / 12), (164.8, 0.08, 1 / 8)):
        f = round(f * d) / d                                                    # tan so nguyen chu ky: lap khong bi giat
        x += np.sin(2 * np.pi * f * t) * a * (0.65 + 0.35 * np.sin(2 * np.pi * lfo * t + f))
    rumble = np.convolve(RNG.standard_normal(len(t)), np.ones(400) / 400, mode="same")
    x += rumble * 6.0 * (0.5 + 0.5 * np.sin(2 * np.pi * (1 / 12) * t))
    for k in range(6):                                                           # vai tieng kim loai xa, rat nho
        at = 4 + k * 7.5
        i = int(at * sr); n = int(2.2 * sr)
        tail = np.sin(2 * np.pi * (330 + 55 * k) * tt(2.2, sr)) * np.exp(-tt(2.2, sr) / 0.7) * 0.06
        x[i:i + n] += tail[:max(0, min(n, len(x) - i))]
    x = x / np.max(np.abs(x)) * 0.7
    x[:sr] *= np.linspace(0, 1, sr)[:len(x[:sr])] * 0 + 1                         # (khong lam mo dau/duoi de lap)
    return x.astype(np.float32), sr


if __name__ == "__main__":
    print("== SFX Man 2 (tong hop)")
    for name, fn in SFX_BUILDERS.items():
        write(SFX, name, fn())
    print("== Nhac nen Man 2")
    x, sr = music_man2()
    write(MUS, "bgm_man2", x, sr)
