/*
 * Decompiled with CFR 0.152.
 * 
 * Could not load the following classes:
 *  com.nokia.mid.ui.FullCanvas
 *  javax.microedition.lcdui.Font
 *  javax.microedition.lcdui.Graphics
 */
import com.nokia.mid.ui.FullCanvas;
import javax.microedition.lcdui.Font;
import javax.microedition.lcdui.Graphics;

public final class n
extends FullCanvas {
    private String[] var_java_lang_String_arr_a = new String[2];
    private Font var_javax_microedition_lcdui_Font_a = Font.getFont((int)32, (int)0, (int)0);
    public static final char[][] var_char_arr_arr_a;
    public int var_int_a = 1;
    private long var_long_a = 0L;
    private int c = 0;
    public int b = 0;

    public final void a(String string, int n2) {
        this.var_java_lang_String_arr_a[n2] = string;
    }

    public final void paint(Graphics graphics) {
        boolean bl = false;
        o o2 = j.var_o_a;
        try {
            Graphics graphics2 = graphics;
            if (o2 != null) {
                graphics2.setClip(0, 0, o.af, o.ag);
                o2.c(graphics2);
                graphics2.setFont(this.var_javax_microedition_lcdui_Font_a);
                graphics2.setClip(0, 0, o.af, o.ag);
                int n2 = o.ag - 2;
                String string = this.var_java_lang_String_arr_a[0];
                String string2 = this.var_java_lang_String_arr_a[1];
                int n3 = 2;
                int n4 = 36;
                for (int i2 = 0; i2 < 2; ++i2) {
                    if (string != null && string.length() > 0) {
                        graphics2.setColor(0);
                        graphics2.drawString(string, n3, n2 - 1, n4);
                        graphics2.drawString(string, n3 + 1, n2, n4);
                        graphics2.drawString(string, n3 - 1, n2, n4);
                        graphics2.drawString(string, n3, n2 + 1, n4);
                        graphics2.setColor(0xFFFFFF);
                        graphics2.drawString(string, n3, n2, n4);
                    }
                    n3 = o.af - 2;
                    string = string2;
                    n4 = 40;
                }
            }
            return;
        }
        catch (Throwable throwable) {
            return;
        }
    }

    private int int_a(int n2) {
        switch (n2) {
            case 48: {
                return 10;
            }
            case 49: {
                return 11;
            }
            case 50: {
                return 12;
            }
            case 51: {
                return 13;
            }
            case 52: {
                return 14;
            }
            case 53: {
                return 15;
            }
            case 54: {
                return 16;
            }
            case 55: {
                return 17;
            }
            case 56: {
                return 18;
            }
            case 57: {
                return 19;
            }
            case 42: {
                return 20;
            }
            case 35: {
                return 21;
            }
            case -6: {
                return 5;
            }
            case -7: {
                return 6;
            }
            case -5: {
                return 7;
            }
        }
        try {
            n2 = this.getGameAction(n2);
        }
        catch (IllegalArgumentException illegalArgumentException) {
            return -1;
        }
        switch (n2) {
            case 6: {
                return 2;
            }
            case 1: {
                return 1;
            }
            case 2: {
                return 3;
            }
            case 5: {
                return 4;
            }
        }
        return -1;
    }

    public final void keyPressed(int n2) {
        boolean bl = false;
        o o2 = j.var_o_a;
        try {
            if (o2 != null) {
                int n3 = this.int_a(n2);
                if (this.var_int_a == 3 && (n3 >= 10 && n3 <= 21 || n3 == 21)) {
                    this.void_a(n3);
                } else {
                    o2.void_c(n3);
                }
            }
            return;
        }
        catch (Throwable throwable) {
            return;
        }
    }

    public final void keyReleased(int n2) {
        boolean bl = false;
        o o2 = j.var_o_a;
        try {
            if (o2 != null) {
                int n3 = this.int_a(n2);
                if (this.var_int_a == 3) {
                    long l2;
                    if (n3 >= 10 && n3 <= 19 && (l2 = System.currentTimeMillis()) - this.var_long_a > 1200L) {
                        char c2 = var_char_arr_arr_a[n3 - 10][var_char_arr_arr_a[n3 - 10].length - 1];
                        o2.a(102, n3, c2);
                        this.b = 0;
                        this.var_long_a = 0L;
                    }
                } else {
                    o2.void_d(this.int_a(n2));
                }
            }
            return;
        }
        catch (Throwable throwable) {
            return;
        }
    }

    public final void showNotify() {
        j.void_a(11);
    }

    public final void hideNotify() {
        j.void_a(12);
    }

    private final void void_a(int n2) {
        long l2 = System.currentTimeMillis();
        this.b = l2 - this.var_long_a < 700L && n2 == this.c ? ++this.b : 0;
        if (n2 == 21) {
            j.var_o_a.a(103, n2, '\u0000');
            return;
        }
        int n3 = n2 - 10;
        this.var_long_a = l2;
        this.c = n2;
        if (n3 < var_char_arr_arr_a.length && var_char_arr_arr_a[n3].length > 0) {
            j.var_o_a.a(this.b > 0 ? 101 : 100, n2, var_char_arr_arr_a[n3][this.b % var_char_arr_arr_a[n3].length]);
        }
    }

    static {
        var_char_arr_arr_a = new char[][]{{' ', '0'}, {'.', ',', '?', '!', '\'', '-', '(', ')', '@', '/', ':', '_', '1'}, {'a', 'b', 'c', '\u00e4', '\u00e5', '2'}, {'d', 'e', 'f', '3'}, {'g', 'h', 'i', '4'}, {'j', 'k', 'l', '5'}, {'m', 'n', 'o', '\u00f6', '6'}, {'p', 'q', 'r', 's', '7'}, {'t', 'u', 'v', '8'}, {'w', 'x', 'y', 'z', '9'}};
    }
}

