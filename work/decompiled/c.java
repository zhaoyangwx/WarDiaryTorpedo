/*
 * Decompiled with CFR 0.152.
 * 
 * Could not load the following classes:
 *  javax.microedition.lcdui.Font
 *  javax.microedition.lcdui.Graphics
 */
import java.util.Vector;
import javax.microedition.lcdui.Font;
import javax.microedition.lcdui.Graphics;

public final class c {
    private static final char[] var_char_arr_a;
    public int[] var_int_arr_a;
    public boolean var_boolean_a = true;
    public final int var_int_a;
    private Font var_javax_microedition_lcdui_Font_a;
    public int b;
    public int c;
    private final int f;
    private final int g;
    private int h = 0;
    public final int d;
    public final int e;
    public final String[] var_java_lang_String_arr_a;

    public c(String string, int n2, int n3) {
        this(string, n2, n3, null);
    }

    public c(String string, int n2, int n3, int n4) {
        this(string, n2, n3, new int[]{n4});
    }

    public c(String string, int n2, int n3, int[] nArray) {
        int n4;
        int n5;
        int n6;
        int n7;
        int n8 = 0;
        int n9 = 0;
        int n10 = 0;
        int n11 = 0;
        int n12 = 0;
        int n13 = 0;
        Vector<String> vector = new Vector<String>(2);
        this.var_int_arr_a = nArray;
        this.var_int_a = n3;
        this.var_javax_microedition_lcdui_Font_a = (this.var_int_a & 1) == 1 ? Font.getFont((int)64, (int)1, (int)0) : Font.getFont((int)64, (int)0, (int)8);
        if (nArray != null) {
            this.g = b.a(nArray[0], 3);
            n7 = b.a(nArray[0], 2);
        } else {
            this.g = 0;
            n7 = 0;
        }
        if (n2 <= n7) {
            this.h = this.g;
        }
        int n14 = 0;
        while (n14 < string.length()) {
            n8 = this.h + n9 * this.var_javax_microedition_lcdui_Font_a.getHeight() < this.g ? n2 - n7 - 5 : n2;
            n11 = n14;
            n13 = 0;
            while (n13 < n8) {
                for (n12 = 0; n12 < var_char_arr_a.length; ++n12) {
                    n10 = string.indexOf(var_char_arr_a[n12], n11);
                    if (n12 == 0 && n11 == n10) {
                        n13 = 1;
                        if (n12 != 0) break;
                        n12 = var_char_arr_a.length;
                        break;
                    }
                    if (n12 != 0 && n10 <= n11 + 1) {
                        n10 = string.indexOf(var_char_arr_a[n12], n11 + 1);
                    }
                    if (n10 == -1) {
                        n10 = string.length();
                    } else if (n12 != 1 && n12 != 0) {
                        ++n10;
                    }
                    if (n11 == n10 || n13 + this.var_javax_microedition_lcdui_Font_a.stringWidth(string.substring(n11, n10)) > n8) continue;
                    n13 += this.var_javax_microedition_lcdui_Font_a.stringWidth(string.substring(n11, n10));
                    n11 = n10;
                    if (n12 != 0) break;
                    n12 = var_char_arr_a.length;
                    break;
                }
                if (n12 != var_char_arr_a.length) continue;
            }
            if (n13 == 0) {
                StringBuffer stringBuffer = new StringBuffer();
                n6 = 0;
                n5 = n14;
                while (n5 < string.length()) {
                    if (this.var_javax_microedition_lcdui_Font_a.stringWidth(stringBuffer.toString()) >= n8) {
                        if (n6 <= 0) break;
                        stringBuffer.deleteCharAt(--n6);
                        break;
                    }
                    stringBuffer.append(string.charAt(n5));
                    ++n5;
                    ++n6;
                }
                n14 += n6;
                vector.addElement(stringBuffer.toString());
            } else {
                vector.addElement(string.substring(n14, n11));
                n14 = n11;
            }
            if (n14 >= 0 && n14 < string.length()) {
                if (string.charAt(n14) == '\n') {
                    ++n14;
                }
                if (string.charAt(n14) == ' ') {
                    ++n14;
                }
            }
            ++n9;
        }
        n14 = vector.size();
        this.var_java_lang_String_arr_a = new String[n14];
        for (n4 = 0; n4 < n14; ++n4) {
            this.var_java_lang_String_arr_a[n4] = vector.elementAt(n4).toString();
        }
        if (this.var_int_arr_a != null) {
            if ((this.var_int_a & 2) != 0) {
                n4 = 0;
                n6 = this.h;
                for (n5 = 0; n5 < n14 && n6 < this.g; n6 += this.var_javax_microedition_lcdui_Font_a.getHeight(), ++n5) {
                    int n15 = this.var_javax_microedition_lcdui_Font_a.stringWidth(this.var_java_lang_String_arr_a[n5]);
                    if (n15 <= n4) continue;
                    n4 = n15;
                }
                this.c = n4 == 0 ? n2 - n7 >> 1 : n2 - (n4 + n7 + 5) >> 1;
            } else {
                this.c = 0;
            }
            this.f = this.c + n7 + 5;
            this.c += b.a(this.var_int_arr_a[0], 4);
            this.b = b.a(this.var_int_arr_a[0], 5);
        } else {
            this.c = 0;
            this.b = 0;
            this.f = 0;
        }
        this.d = n2;
        this.e = Math.max(n14 * this.var_javax_microedition_lcdui_Font_a.getHeight() + this.h, this.g);
    }

    public final void a(Graphics graphics, int n2, int n3) {
        graphics.setFont(this.var_javax_microedition_lcdui_Font_a);
        int n4 = this.var_java_lang_String_arr_a.length;
        int n5 = this.h;
        for (int i2 = 0; i2 < n4; ++i2) {
            boolean bl;
            boolean bl2 = bl = n5 < this.g;
            if ((this.var_int_a & 2) == 2 && !bl) {
                graphics.drawString(this.var_java_lang_String_arr_a[i2], n2 + (this.d >> 1), n3 + n5, 17);
            } else {
                graphics.drawString(this.var_java_lang_String_arr_a[i2], n2 + (bl ? this.f : 0), n3 + n5, 20);
            }
            n5 += this.var_javax_microedition_lcdui_Font_a.getHeight();
        }
        if (this.var_int_arr_a != null && this.var_boolean_a) {
            b.a(n2 + this.c, n3 + this.b, this.var_int_arr_a[0], graphics);
        }
    }

    static {
        var_char_arr_a = new char[]{'\n', ' ', '-'};
    }
}

