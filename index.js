import { spawn } from "node:child_process";
import { copyFileSync, existsSync, mkdirSync } from "node:fs";
import { homedir } from "node:os";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));
let current = null;

function dataDir() {
  const base = process.env.LOCALAPPDATA || process.env.APPDATA || homedir();
  return join(base, "DIY Deskpet");
}

/**
 * The desktop pet writes its config and presets next to the executable.
 * Copy it to a writable per-user directory instead of running it from
 * node_modules, so upgrades and reinstalls never destroy user data.
 */
function prepareRuntime() {
  const dir = dataDir();
  mkdirSync(dir, { recursive: true });

  const exe = join(dir, "DesktopPet.exe");
  try {
    copyFileSync(join(here, "bin", "DesktopPet.exe"), exe);
  } catch (error) {
    // If an older pet instance is still running, keep using the existing exe.
    if (!existsSync(exe)) {
      throw error;
    }
  }

  const char = join(dir, "char.png");
  if (!existsSync(char)) {
    copyFileSync(join(here, "bin", "char.png"), char);
  }

  return exe;
}

export function apply(ctx, config = {}) {
  if (process.platform !== "win32") {
    return;
  }

  ctx.effect(() => {
    if (config.autoStart === false) {
      return () => {};
    }

    const exe = prepareRuntime();
    if (current) {
      try { current.kill(); } catch {}
      current = null;
    }

    const child = spawn(exe, [], {
      cwd: dataDir(),
      stdio: "ignore",
      windowsHide: false
    });
    current = child;

    child.once("error", (error) => {
      console.error("[dsh-diy-deskpet] failed to start DesktopPet.exe:", error.message);
    });
    child.once("exit", () => {
      if (current === child) {
        current = null;
      }
    });

    return () => {
      if (current === child) {
        current = null;
      }
      try { child.kill(); } catch {}
    };
  });
}
