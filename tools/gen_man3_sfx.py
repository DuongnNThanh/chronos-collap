"""Am thanh TONG HOP cho Man 3 "Nghich ly quyen luc" (tu sinh bang numpy, khong ban quyen).
Chay:  python tools/gen_man3_sfx.py
Ghi vao Assets/Audio/Resources/SFX/m3_<ten>.wav, Assets/Audio/Resources/Music/bgm_man3.wav va amb_man3.wav.
KHONG ghi de: ten nao da co file (.wav/.ogg/.mp3) thi bo qua. Muon thay bang file that (Freesound/Pixabay):
xoa file .wav cung ten roi tha file moi CUNG TEN vao dung thu muc (xem docs/AmThanh_DanhSach.md muc Man 3).
Them --force de tao lai toan bo.
"""
import os, sys, wave
import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SFX = os.path.join(ROOT, "Assets", "Audio", "Resources", "SFX")
MUS = os.path.join(ROOT, "Assets", "Audio", "Resources", "Music")
SR = 32000
FORCE = "--force" in sys.argv
RNG = np.random.default_rng(1933)


# ---------------------------------------------------------------- cong cu co ban
def tt(d): return np.arange(int(SR * d)) / SR
def noise(d): return RNG.standard_normal(int(SR * d)).astype(np.float32)
def lp(x, k): return np.convolve(x, np.ones(k) / k, mode="same").astype(np.float32)
def hp(x, k): return (x - lp(x, k)).astype(np.float32)
def bp(x, lo_k, hi_k): return lp(hp(x, lo_k), hi_k)
def sine(f, d, ph=0.0): return np.sin(2 * np.pi * f * tt(d) + ph).astype(np.float32)
def env_exp(d, tau): return np.exp(-tt(d) / tau).astype(np.float32)
def sweep(f0, f1, d):
    ph = 2 * np.pi * np.cumsum(np.linspace(f0, f1, int(SR * d))) / SR
    return np.sin(ph).astype(np.float32)
def zeros(d): return np.zeros(int(SR * d), dtype=np.float32)


def mix(*xs):
    """Tron nhieu doan am thanh dai ngan khac nhau (doan ngan duoc dem 0 phia sau)."""
    out = np.zeros(max(len(x) for x in xs), dtype=np.float32)
    for x in xs: out[:len(x)] += x
    return out


def fade(x, ms_in=4, ms_out=10):
    x = x.copy()
    a, b = max(1, int(SR * ms_in / 1000)), max(1, int(SR * ms_out / 1000))
    x[:a] *= np.linspace(0, 1, a); x[-b:] *= np.linspace(1, 0, b)
    return x


def norm(x, peak=0.8):
    m = float(np.max(np.abs(x))) or 1.0
    return (x / m * peak).astype(np.float32)


def put(x, at, y, gain=1.0):
    i = int(at * SR)
    end = min(len(x), i + len(y))
    if end > i: x[i:end] += y[:end - i] * gain
    return x


def reverb(x, room=0.35, tail=1.2):
    """Vang phong don gian: nhieu tieng doi lech thoi gian, tat dan."""
    out = np.concatenate([x, zeros(tail)])
    for k, (dt, g) in enumerate([(0.031, .5), (0.047, .42), (0.071, .35), (0.113, .27), (0.167, .2), (0.241, .14), (0.353, .09)]):
        out = put(out, dt, lp(x, 3 + k * 2), g * room)
    return out


def exists(folder, name):
    return any(os.path.exists(os.path.join(folder, name + e)) for e in (".wav", ".ogg", ".mp3"))


def write(folder, name, x):
    if exists(folder, name) and not FORCE:
        print("   (bo qua, da co file)", name); return
    os.makedirs(folder, exist_ok=True)
    data = (np.clip(x, -1, 1) * 32000).astype(np.int16)
    with wave.open(os.path.join(folder, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(data.tobytes())
    print("   ", name, "%.2fs" % (len(x) / SR))


def sfx(name, x, peak=0.8):
    write(SFX, name, fade(norm(x, peak)))


# ---------------------------------------------------------------- vien gach
def thump(f=110, d=0.25, tau=0.06, click=0.4):
    x = sine(f, d) * env_exp(d, tau) + sweep(f * 1.8, f * 0.7, d) * env_exp(d, tau * 0.6) * 0.5
    return x + lp(noise(d), 4) * env_exp(d, 0.012) * click


def metal(fs=(2100, 3400, 5230, 6890), d=0.6, tau=0.12):
    x = zeros(d)
    for i, f in enumerate(fs):
        x += sine(f * (1 + RNG.uniform(-.01, .01)), d) * env_exp(d, tau / (1 + i * .4)) / (1 + i * .5)
    return x


def bell(f, d=1.2, tau=0.4):
    return (sine(f, d) + .5 * sine(f * 2.01, d) * env_exp(d, tau * .5) + .25 * sine(f * 3.03, d) * env_exp(d, tau * .3)) * env_exp(d, tau)


def squelch(d=0.25, f0=320, f1=110):
    x = sweep(f0, f1, d) * env_exp(d, d * 0.5) * 0.6
    n = lp(noise(d), 18) * (0.5 + 0.5 * np.sin(2 * np.pi * 37 * tt(d))) * env_exp(d, d * 0.4)
    return x + n * 1.2


def click(f=2400, d=0.05):
    return sine(f, d) * env_exp(d, 0.006) + bp(noise(d), 3, 2) * env_exp(d, 0.004) * 0.6


def whoosh(d=0.35, rising=True):
    n = bp(noise(d), 40, 3)
    e = np.sin(np.linspace(0, np.pi, len(n))) ** (1.5 if rising else 0.8)
    if not rising: e = e[::-1] * np.linspace(1, 0.2, len(n))
    return n * e


def step(d=0.22):
    return lp(noise(d), 30) * env_exp(d, 0.03) * 1.4 + sine(70, d) * env_exp(d, 0.04)


# ---------------------------------------------------------------- hieu ung Man 3
def build_sfx():
    print("Hieu ung Man 3 ->", SFX)

    # Giao dien
    sfx("m3_cham", thump(140, .18, .03, .6) * .7 + lp(noise(.18), 6) * env_exp(.18, .015) * .4, .55)
    x = zeros(.45)
    for i, f in enumerate([233, 185]):
        put(x, i * .14, lp(np.sign(sine(f, .2)) * env_exp(.2, .08), 6))
    sfx("m3_sai", x, .5)
    sfx("m3_mo_panel", mix(whoosh(.32, True), click(1800, .05) * .3), .5)
    sfx("m3_dong_panel", mix(whoosh(.26, False), thump(160, .12, .03, .3) * .4), .45)
    x = lp(noise(.25), 5) * env_exp(.25, .05) * .4
    put(x, .05, bell(659, .5, .15) * .5); put(x, .14, bell(880, .55, .18) * .5)
    sfx("m3_nhat_do", x, .55)
    sfx("m3_phim_ket", mix(click(2600, .045), sine(620, .05) * env_exp(.05, .01) * .6), .5)
    x = lp(np.sign(sine(140, .45)) + .5 * np.sign(sine(147, .45)), 8) * env_exp(.45, .3)
    sfx("m3_ket_sai", x + metal((900, 1500), .45, .05) * .3, .6)
    x = zeros(1.8)
    put(x, 0, thump(70, .5, .1, .9)); put(x, .02, metal((1200, 1900, 3100), .4, .06) * .6)
    put(x, .3, bp(noise(1.4), 60, 10) * (0.5 + 0.5 * np.sin(2 * np.pi * np.linspace(3, 9, int(SR * 1.4)) * tt(1.4))) * np.linspace(.8, 0, int(SR * 1.4)) * .5)
    put(x, .3, sweep(260, 170, 1.4) * np.linspace(.4, 0, int(SR * 1.4)) * .25)
    sfx("m3_ket_mo", reverb(x, .3, .6), .8)
    x = zeros(.6)
    for i in range(6): put(x, i * .08 + RNG.uniform(0, .02), lp(noise(.06), 2) * env_exp(.06, .008))
    sfx("m3_ghi_chep", hp(x, 6), .35)
    sfx("m3_muc_tieu", bell(880, 1.0, .35) * .6 + bell(1318, 1.0, .25) * .4, .4)
    x = zeros(1.6)
    for i, f in enumerate([523, 659, 784, 1046]): put(x, i * .11, bell(f, 1.2, .35))
    sfx("m3_thanh_tuu", reverb(x, .4, .8), .6)

    # Vat the trong phong
    x = zeros(.7)
    for i in range(40):
        put(x, i * .015 + RNG.uniform(0, .006), bp(noise(.02), 6, 2) * env_exp(.02, .006) * RNG.uniform(.3, 1))
    sfx("m3_xe_vai", x + bp(noise(.7), 8, 3) * np.linspace(1, 0, int(SR * .7)) * .4, .75)
    x = zeros(.9)
    put(x, 0, metal(d=.5)); put(x, .22, metal(d=.4) * .5); put(x, .36, metal(d=.3) * .25)
    sfx("m3_chia_khoa_roi", x, .6)
    x = zeros(1.0)
    put(x, 0, click(1500, .06)); put(x, .02, metal((2300, 3700), .2, .03) * .5)
    slide = lp(noise(.5), 25) * np.sin(np.linspace(0, np.pi, int(SR * .5))) * 1.5
    put(x, .18, slide); put(x, .66, thump(120, .25, .05, .6) * .8)
    sfx("m3_mo_ngan_keo", x, .7)
    sfx("m3_mat_chop", squelch(.25), .5)
    x = zeros(1.6)
    for i in range(7): put(x, i * .2 + RNG.uniform(0, .05), squelch(.18, RNG.uniform(260, 420), RNG.uniform(90, 140)) * RNG.uniform(.5, 1))
    put(x, 0, sweep(80, 160, 1.6) * np.linspace(0, .5, int(SR * 1.6)))
    sfx("m3_mat_co_giat", x, .7)
    x = sweep(1300, 380, .05) * env_exp(.05, .02)
    x = np.concatenate([x, zeros(.15)]); put(x, .045, lp(noise(.08), 3) * env_exp(.08, .015) * .3)
    sfx("m3_giot_mau", reverb(x, .25, .3), .5)
    x = zeros(1.2)
    for at in (0, .28): put(x, at, sine(52, .22) * env_exp(.22, .07) + lp(noise(.22), 40) * env_exp(.22, .03) * .6, 1 if at == 0 else .7)
    sfx("m3_tim_dap", x, .8)
    x = zeros(.8)
    for f in (2600, 3900, 5200): put(x, 0, sine(f, .8) * (0.6 + 0.4 * np.sin(2 * np.pi * 9 * tt(.8))) * np.sin(np.linspace(0, np.pi, int(SR * .8))) * .3)
    sfx("m3_kinh_lup", x, .4)
    sfx("m3_tich_tac", mix(click(3200, .03) * .7, sine(900, .04) * env_exp(.04, .006) * .5), .35)
    x = zeros(2.6)
    for at, g in ((0, 1), (.24, .9), (.48, 1), (1.4, .8), (1.62, .95)):
        put(x, at, reverb(thump(85, .3, .07, 1.0), .25, .2), g)
    sfx("m3_go_cua", x, .85)
    x = zeros(2.6)
    for i in range(5): put(x, .15 + i * .48, step(), .6 + .1 * (i % 2))
    sfx("m3_buoc_chan", lp(x, 6), .45)
    x = bp(noise(.4), 10, 2) * (0.5 + 0.5 * np.sign(np.sin(2 * np.pi * 26 * tt(.4)))) * np.sin(np.linspace(0, np.pi, int(SR * .4)))
    sfx("m3_lat_trang", lp(x, 2), .45)

    # Mo man & canh ket
    d = 2.8
    x = bp(noise(d), 20, 2) * np.linspace(0, 1, int(SR * d)) ** 3 * .7
    put(x, 0, sweep(60, 420, d) * np.linspace(0, .6, int(SR * d)))
    x = np.concatenate([x, zeros(1.2)]); put(x, d, thump(45, 1.2, .35, 1.2))
    sfx("m3_xuyen_thoi_gian", reverb(x, .4, 1.0), .8)
    d = 3.0
    crack = zeros(d)
    for i in range(120): put(crack, RNG.uniform(0, d - .02), bp(noise(.01), 3, 2) * RNG.uniform(.2, 1))
    x = lp(noise(d), 12) * np.minimum(1, tt(d) * 6) * .8 + crack * .5
    put(x, 0, whoosh(.6, True) * 1.5)
    sfx("m3_lua_xanh", x * np.linspace(1, .6, int(SR * d)), .7)
    d = 3.2
    br = np.cumsum(noise(d)); br = hp(br / (np.max(np.abs(br)) or 1), 2000)
    x = lp(br, 60) * np.sin(np.linspace(0, np.pi, int(SR * d))) ** .7 * 3
    for i in range(30): put(x, RNG.uniform(.2, d - .1), bp(noise(.03), 4, 2) * env_exp(.03, .01) * .3)
    sfx("m3_rung_chuyen", x, .85)
    x = zeros(1.4)
    put(x, 0, thump(60, .6, .12, 1.4)); put(x, .01, bp(noise(.3), 4, 2) * env_exp(.3, .05))
    put(x, .25, sweep(320, 200, .9) * np.linspace(.5, 0, int(SR * .9)) * .4)
    sfx("m3_cua_bat", reverb(x, .35, .8), .9)
    x = noise(.04) * env_exp(.04, .008) * 1.5
    x = np.concatenate([x, zeros(1.4)]); put(x, 0, thump(55, .8, .2, .2) * 1.2); put(x, .02, lp(noise(1.2), 8) * env_exp(1.2, .25) * .4)
    sfx("m3_sung", reverb(x, .5, 1.2), .95)
    x = zeros(.8)
    put(x, 0, thump(65, .5, .1, .8)); put(x, .05, lp(noise(.4), 10) * env_exp(.4, .08) * .7); put(x, .25, thump(90, .3, .05, .4) * .4)
    sfx("m3_nga", x, .8)
    d = 2.6
    x = zeros(d)
    t = 0.0
    while t < d - .03:
        put(x, t, click(RNG.uniform(3000, 5500), .015) * RNG.uniform(.3, 1)); t += RNG.uniform(.018, .05)
    sfx("m3_bo_cap", x * np.sin(np.linspace(0, np.pi, int(SR * d))) ** .4, .5)
    d = 3.6
    x = bp(noise(d), 15, 2) * np.linspace(0, 1, int(SR * d)) ** 2
    put(x, 0, sweep(400, 40, d) * np.linspace(.2, .8, int(SR * d)))
    put(x, 0, lp(np.cumsum(noise(d)) / 300, 80) * np.linspace(.5, 1, int(SR * d)))
    x[-int(SR * .05):] *= np.linspace(1, 0, int(SR * .05))
    sfx("m3_sup_do", x, .9)


# ---------------------------------------------------------------- nhac nen & moi truong
def build_music():
    print("Nhac nen / moi truong Man 3 ->", MUS)
    d = 64.0                                     # 64 giay, lap lien mach
    n = int(SR * d)
    t = tt(d)
    lfo = 0.5 + 0.5 * np.sin(2 * np.pi * t / 16.0)
    # Nen tram: D2 + A2 + net lech nua cung (Eb) cham rai -> cang thang
    x = (np.sin(2 * np.pi * 73.42 * t) * .5 + np.sin(2 * np.pi * 110.0 * t) * .3 +
         np.sin(2 * np.pi * 77.78 * t) * .18 * lfo + np.sin(2 * np.pi * 36.71 * t) * .35).astype(np.float32)
    x *= (0.75 + 0.25 * np.sin(2 * np.pi * t / 8.0)).astype(np.float32)
    # Gio u u
    x += lp(noise(d), 120) * 3.0 * (0.4 + 0.6 * lfo).astype(np.float32)
    # Trong tran xa (nhip hanh quan cham) moi 2 giay, lan thu 4 manh hon
    for i in range(int(d / 2)):
        put(x, i * 2.0, reverb(thump(48, .9, .25, .5), .5, .8), .9 if i % 4 == 0 else .45)
    # Giai dieu piano tram, thua (Re thu): D A F E D C# D
    notes = [293.7, 220.0, 349.2, 329.6, 293.7, 277.2, 293.7, 0, 233.1, 220.0, 196.0, 220.0]
    for i, f in enumerate(notes * 2):
        if f == 0: continue
        at = 4.0 + i * 2.5
        if at > d - 3: break
        tone = (sine(f, 2.4) + .35 * sine(f * 2, 2.4) * env_exp(2.4, .3)) * env_exp(2.4, .7)
        put(x, at, reverb(tone, .45, 1.0), .22)
    # Noi hai dau de lap lien mach
    k = int(SR * 2)
    x[:k] = x[:k] * np.linspace(0, 1, k) + x[-k:] * np.linspace(1, 0, k)
    x = x[:-k]
    write(MUS, "bgm_man3", norm(x, .6))

    d = 40.0
    t = tt(d)
    x = lp(noise(d), 60) * 1.5                   # tieng phong, quat tran
    x += (np.sin(2 * np.pi * 50 * t) * .03).astype(np.float32)   # u u dien
    for at in (6.0, 24.0):                        # coi bao dong xa
        sd = 9.0
        siren = np.sin(2 * np.pi * np.cumsum(520 + 160 * np.sin(2 * np.pi * tt(sd) / 2.2)) / SR).astype(np.float32)
        put(x, at, lp(siren, 6) * np.sin(np.linspace(0, np.pi, int(SR * sd))) * .08)
    for at in (14.0, 33.0):                       # buoc chan linh gac hanh lang
        for i in range(6): put(x, at + i * .55, lp(step(), 20), .25)
    k = int(SR * 2)
    x[:k] = x[:k] * np.linspace(0, 1, k) + x[-k:] * np.linspace(1, 0, k)
    x = x[:-k]
    write(MUS, "amb_man3", norm(x, .5))


if __name__ == "__main__":
    build_sfx()
    build_music()
    print("Xong. Mo Unity de nap file moi.")
