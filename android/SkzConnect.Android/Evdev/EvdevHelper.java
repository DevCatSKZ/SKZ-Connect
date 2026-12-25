package com.devcatskz.skzconnect;

import java.io.BufferedReader;
import java.io.FileDescriptor;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStreamReader;
import java.io.OutputStream;
import java.lang.reflect.Method;
import java.util.HashSet;
import java.util.Set;

/**
 * Liest Eingabegeräte (/dev/input/eventN) mit den Rechten der Shell und reicht ihre Ereignisse an SKZ Connect weiter.
 * Läuft per app_process in einem eigenen Prozess (Shizuku oder Root), weil Apps diese Dateien nicht öffnen dürfen.
 *
 * Eingabe: je Gerät eine Zeile „Nummer g|r Tasten Pfad“ (siehe EvdevHelperProtocol.cs). Endet die Eingabe, endet der
 * Helfer; der Kernel gibt die Geräte dann wieder für Android frei. Nur Klassen aus java.*, damit der Teil ohne Gerät
 * prüfbar bleibt.
 */
public final class EvdevHelper {
    private static final int EVIOCGRAB = 0x40044590;
    private static final int STATUS = 0xFF, OPENED = 1, GRABBED = 2, GONE = 3, OPEN_FAILED = 4, GRAB_FAILED = 5;
    private static final int EV_KEY = 1;
    /** Spätestens dann übernehmen, auch wenn noch eine Taste gemeldet ist. */
    private static final long GRAB_DEADLINE_MS = 2000;

    /** Ungepuffert – System.out verschluckte Fehler. */
    private static final OutputStream OUT = new FileOutputStream(FileDescriptor.out);

    private EvdevHelper() {
    }

    public static void main(String[] args) throws IOException {
        BufferedReader in = new BufferedReader(new InputStreamReader(System.in, "UTF-8"));
        String line;
        while ((line = in.readLine()) != null) {
            String[] parts = line.split(" ", 4);
            if (parts.length == 4) {
                Set<Integer> pressed = new HashSet<>();
                if (!parts[2].equals("-")) {
                    for (String key : parts[2].split(",")) {
                        pressed.add(Integer.parseInt(key));
                    }
                }
                new Reader(Integer.parseInt(parts[0]), parts[1].equals("g"), pressed, parts[3]).start();
            }
        }
        System.exit(0);
    }

    /** Ein Block ist {Gerät, Art, Nummer (2), Wert (4)}, Little Endian. */
    private static void put(byte[] block, int at, int device, int type, int code, int value) {
        block[at] = (byte) device;
        block[at + 1] = (byte) type;
        block[at + 2] = (byte) code;
        block[at + 3] = (byte) (code >> 8);
        block[at + 4] = (byte) value;
        block[at + 5] = (byte) (value >> 8);
        block[at + 6] = (byte) (value >> 16);
        block[at + 7] = (byte) (value >> 24);
    }

    private static void send(byte[] blocks, int length) {
        synchronized (OUT) {
            try {
                OUT.write(blocks, 0, length);
            } catch (IOException e) {
                System.exit(0); // SKZ Connect ist weg
            }
        }
    }

    private static void status(int device, int code) {
        byte[] block = new byte[8];
        put(block, 0, device, STATUS, code, 0);
        send(block, block.length);
    }

    private static final class Reader extends Thread {
        private final int index;
        private final boolean grab;
        private final Set<Integer> pressed;
        private final String path;
        private boolean grabDone;

        Reader(int index, boolean grab, Set<Integer> pressed, String path) {
            this.index = index;
            this.grab = grab;
            this.pressed = pressed;
            this.path = path;
        }

        @Override
        public void run() {
            try (FileInputStream file = new FileInputStream(path)) {
                status(index, OPENED);
                if (grab) {
                    if (pressed.isEmpty()) {
                        grab(file.getFD());
                    } else {
                        grabLater(file.getFD());
                    }
                }
                read(file);
                status(index, GONE);
            } catch (IOException e) {
                System.err.println(path + ": " + e.getMessage());
                status(index, OPEN_FAILED);
            }
        }

        /** struct input_event: Zeit (2 × long), Art, Nummer, Wert. */
        private void read(FileInputStream file) {
            int time = System.getProperty("os.arch", "").contains("64") ? 16 : 8;
            int size = time + 8;
            byte[] in = new byte[size * 64];
            byte[] out = new byte[8 * 64];
            while (true) {
                int length;
                try {
                    length = file.read(in);
                } catch (IOException e) {
                    return; // Gerät abgezogen oder getrennt
                }
                if (length < size) {
                    return;
                }
                int count = length / size;
                for (int i = 0; i < count; i++) {
                    int at = i * size + time;
                    int type = u16(in, at), code = u16(in, at + 2);
                    int value = u16(in, at + 4) | u16(in, at + 6) << 16;
                    put(out, i * 8, index, type, code, value);
                    if (type == EV_KEY) {
                        track(file, code, value != 0);
                    }
                }
                send(out, count * 8);
            }
        }

        private static int u16(byte[] data, int at) {
            return data[at] & 0xFF | (data[at + 1] & 0xFF) << 8;
        }

        private void track(FileInputStream file, int code, boolean down) {
            FileDescriptor fd = null;
            synchronized (this) {
                if (!grab || grabDone) {
                    return;
                }
                if (down) {
                    pressed.add(code);
                } else {
                    pressed.remove(code);
                }
                if (pressed.isEmpty()) {
                    try {
                        fd = file.getFD();
                    } catch (IOException e) {
                        return;
                    }
                }
            }
            if (fd != null) {
                grab(fd);
            }
        }

        private void grabLater(final FileDescriptor fd) {
            Thread timer = new Thread() {
                @Override
                public void run() {
                    try {
                        Thread.sleep(GRAB_DEADLINE_MS);
                    } catch (InterruptedException e) {
                        return;
                    }
                    grab(fd);
                }
            };
            timer.setDaemon(true);
            timer.start();
        }

        private void grab(FileDescriptor fd) {
            synchronized (this) {
                if (grabDone) {
                    return;
                }
                grabDone = true;
            }
            try {
                ioctl(fd, EVIOCGRAB);
                status(index, GRABBED);
            } catch (Exception | LinkageError e) {
                Throwable cause = e.getCause() != null ? e.getCause() : e;
                System.err.println(path + ": " + cause);
                status(index, GRAB_FAILED);
            }
        }
    }

    /**
     * android.system.Os.ioctlInt ist keine öffentliche Schnittstelle, mit app_process aber erreichbar. Bis Android 11 hat
     * sie einen dritten Wert (Int32Ref, davor MutableInt). In allen Fassungen bekommt der Kernel einen Zeiger; EVIOCGRAB
     * prüft nur, ob er ungleich 0 ist – übernommen wird also immer.
     */
    private static void ioctl(FileDescriptor fd, int command) throws Exception {
        for (Method method : Class.forName("android.system.Os").getMethods()) {
            if (!method.getName().equals("ioctlInt")) {
                continue;
            }
            Class<?>[] types = method.getParameterTypes();
            if (types.length == 2) {
                method.invoke(null, fd, command);
            } else {
                method.invoke(null, fd, command, types[2].getConstructor(int.class).newInstance(1));
            }
            return;
        }
        throw new NoSuchMethodException("ioctlInt");
    }
}
