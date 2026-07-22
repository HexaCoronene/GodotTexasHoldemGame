"""Batch synthesize all poker commentary phrases with Klee voice."""
import subprocess, os, sys

PHRASES = [
    # Phase announcements
    ("新的一局！", "new_game"),
    ("发牌啦", "deal_cards"),
    ("翻牌", "flop"),
    ("转牌", "turn"),
    ("河牌", "river"),
    # Player actions (for action bubbles)
    ("弃牌", "fold"),
    ("过牌", "check"),
    ("跟注", "call"),
    ("加注", "raise"),
    ("全下", "allin"),
    # Win/lose
    ("赢了！", "win"),
    ("轮到你了", "your_turn"),
    # Numbers (for bet amounts)
    ("十", "10"), ("二十", "20"), ("三十", "30"), ("四十", "40"),
    ("五十", "50"), ("六十", "60"), ("八十", "80"), ("一百", "100"),
    ("两百", "200"), ("五百", "500"),
    # Big moments
    ("哇", "wow"),
    ("底池好大", "big_pot"),
]

OUTPUT_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "assets", "sounds", "klee")
os.makedirs(OUTPUT_DIR, exist_ok=True)

PYTHON = "D:/ProgramData/anaconda3/python.exe"
WORKDIR = "D:/GPT-SoVITS"
ENV = {**os.environ, "PYTHONPATH": "D:/GPT-SoVITS"}

for i, (text, name) in enumerate(PHRASES):
    out_path = os.path.join(OUTPUT_DIR, f"{name}.wav")
    if os.path.exists(out_path) and os.path.getsize(out_path) > 1000:
        print(f"[{i+1}/{len(PHRASES)}] SKIP {name}: already exists")
        continue
    print(f"[{i+1}/{len(PHRASES)}] {name}: {text}")
    cmd = [PYTHON, "synthesize_klee.py", "--text", text, "--output", out_path, "--speed", "1.1", "--temperature", "0.8"]
    r = subprocess.run(cmd, cwd=WORKDIR, env=ENV, capture_output=True, text=True)
    if r.returncode != 0:
        print(f"  ERROR: {r.stderr[:200]}")
    else:
        size = os.path.getsize(out_path) if os.path.exists(out_path) else 0
        print(f"  OK ({size} bytes)")

print(f"\nDone! All files in: {OUTPUT_DIR}")
