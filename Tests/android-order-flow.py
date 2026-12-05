"""Exercise the Android order flow on an emulator with a fresh SvoyMaster install."""

import os
import re
import subprocess
import time
import xml.etree.ElementTree as ET
from pathlib import Path


PACKAGE = "ru.study.svoymaster"
HIERARCHY = "/sdcard/svoymaster-order-flow.xml"
ARTIFACTS = Path("artifacts/smoke")


def adb(*args):
    return subprocess.run(
        [os.environ.get("ADB", "adb"), *args], check=True, capture_output=True, timeout=25
    ).stdout


def bounds(node):
    return tuple(map(int, re.findall(r"\d+", node.get("bounds", ""))))


class Screen:
    def __init__(self):
        self.xml = b""

    def read(self):
        adb("shell", "uiautomator", "dump", HIERARCHY)
        self.xml = adb("exec-out", "cat", HIERARCHY)
        return list(ET.fromstring(self.xml).iter("node"))

    @staticmethod
    def matches(node, text, widget=None):
        return (node.get("package") == PACKAGE
                and (widget is None or node.get("class", "").endswith("." + widget))
                and (text is None or text in (node.get("text"), node.get("content-desc"), node.get("hint"))))

    def find(self, text, widget=None, scroll=False):
        for _ in range(5):
            try:
                nodes = self.read()
            except (subprocess.CalledProcessError, ET.ParseError):
                time.sleep(0.3)
                continue
            for node in nodes:
                if self.matches(node, text, widget):
                    return node
            if scroll:
                _, top, width, bottom = bounds(nodes[0])
                height = bottom - top
                adb("shell", "input", "swipe", str(width // 2), str(top + height * 4 // 5),
                    str(width // 2), str(top + height // 3), "350")
            time.sleep(0.2)
        raise AssertionError(f"Expected Android control: {text or widget!r}")

    def tap(self, text, widget=None, scroll=False):
        left, top, right, bottom = bounds(self.find(text, widget, scroll))
        adb("shell", "input", "tap", str((left + right) // 2), str((top + bottom) // 2))

    def enter(self, hint, value):
        self.tap(hint, "EditText", scroll=True)
        adb("shell", "input", "text", value)
        adb("shell", "input", "keyevent", "KEYCODE_BACK")

    def expect_absent(self, text):
        if any(self.matches(node, text) for node in self.read()):
            raise AssertionError(f"Unexpected Android control: {text!r}")


def create_order(screen, master, row, auto_pay=False):
    screen.tap("Я клиент")
    screen.tap(master, scroll=True)
    screen.tap("Создать заявку", scroll=True)
    screen.enter("Ваше имя", "Test%sCustomer")
    screen.enter("Телефон, 11 цифр", "89990000000")
    screen.enter("Адрес в Екатеринбурге", "Test%sAddress")
    if auto_pay:
        screen.tap(None, "Switch", scroll=True)
    screen.tap("Отправить заявку", scroll=True)
    screen.tap("Понятно")
    screen.tap(row)
    screen.find("Новая")
    screen.tap("К выбору роли", scroll=True)


def restart_app():
    adb("shell", "am", "force-stop", PACKAGE)
    adb("shell", "monkey", "-p", PACKAGE, "-c", "android.intent.category.LAUNCHER", "1")


def run(screen):
    restart_app()
    screen.tap("Я клиент")
    screen.tap("Мои заявки")
    screen.find("Активных заявок пока нет.")
    screen.tap("История")
    screen.find("История заявок пока пуста.")
    restart_app()

    plumbing = "№1: Сантехника"
    cleaning = "№2: Уборка"
    create_order(screen, "Алексей", plumbing, auto_pay=True)
    create_order(screen, "Ирина", cleaning)
    print("Created orders for Alexey and Irina.", flush=True)

    screen.tap("Я мастер")
    screen.find(plumbing)
    screen.expect_absent(cleaning)
    screen.tap("Алексей", "EditText")
    screen.tap("Ирина")
    screen.find(cleaning)
    screen.expect_absent(plumbing)
    screen.tap("Ирина", "EditText")
    screen.tap("Алексей")
    screen.tap(plumbing)
    screen.tap("Принять заявку", scroll=True)
    screen.tap("Работа выполнена", scroll=True)
    screen.tap("К выбору роли", scroll=True)

    screen.tap("Я клиент")
    screen.tap("Мои заявки")
    screen.tap(plumbing, scroll=True)
    screen.find("Подтвердите выполнение")
    screen.tap("Подтвердить выполнение", scroll=True)
    screen.tap("Подтвердить")
    screen.find("Завершена")
    print("Completed Alexey's order as the customer.", flush=True)
    restart_app()

    screen.tap("Я клиент")
    screen.tap("Мои заявки")
    screen.find(cleaning)
    screen.expect_absent(plumbing)
    screen.tap("История")
    screen.find(plumbing)
    screen.find("Завершена")
    screen.expect_absent(cleaning)
    (ARTIFACTS / "svoymaster-order-history.png").write_bytes(adb("exec-out", "screencap", "-p"))
    screen.tap(plumbing)
    screen.find("Демо: оплачено 1500 ₽\nАвтоплатёж (демо): Включён", scroll=True)
    print("PASS: separate master orders, completion and order history after Android app restart.")


if __name__ == "__main__":
    if adb("shell", "getprop", "ro.kernel.qemu").strip() != b"1":
        raise SystemExit("Run the Android order flow on an emulator with a fresh install.")
    ARTIFACTS.mkdir(parents=True, exist_ok=True)
    screen = Screen()
    try:
        run(screen)
    except Exception:
        (ARTIFACTS / "svoymaster-order-flow-failed.xml").write_bytes(screen.xml)
        (ARTIFACTS / "svoymaster-order-flow-failed.png").write_bytes(adb("exec-out", "screencap", "-p"))
        raise
