import ctypes
import sys
import winreg
from pathlib import Path

RUN = r"Software\Microsoft\Windows\CurrentVersion\Run"
NAME = "DesktopCritter"
ASKED = Path(__file__).with_name("startup-asked.txt")


def enabled():
    with winreg.OpenKey(winreg.HKEY_CURRENT_USER, RUN) as key:
        try:
            winreg.QueryValueEx(key, NAME)
            return True
        except FileNotFoundError:
            return False


def enable(on):
    ASKED.touch()
    with winreg.OpenKey(winreg.HKEY_CURRENT_USER, RUN, 0, winreg.KEY_SET_VALUE) as key:
        if on:
            python = Path(sys.executable).with_name("pythonw.exe")
            winreg.SetValueEx(key, NAME, 0, winreg.REG_SZ, f'"{python}" "{Path(__file__).with_name("pet.pyw")}"')
        else:
            try:
                winreg.DeleteValue(key, NAME)
            except FileNotFoundError:
                pass


def ask_once():
    if not ASKED.exists():
        yes_no_question_on_top = 0x4 | 0x20 | 0x40000
        answer = ctypes.windll.user32.MessageBoxW(0, "Want me to show up whenever you start your PC? :3\n\nYou can change this in my right-click menu.", "Desktop critter", yes_no_question_on_top)
        enable(answer == 6)
