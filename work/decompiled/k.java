/*
 * Decompiled with CFR 0.152.
 * 
 * Could not load the following classes:
 *  javax.microedition.media.Manager
 *  javax.microedition.media.Player
 *  javax.microedition.media.PlayerListener
 *  javax.microedition.media.control.VolumeControl
 */
import java.io.ByteArrayInputStream;
import java.io.InputStream;
import javax.microedition.media.Manager;
import javax.microedition.media.Player;
import javax.microedition.media.PlayerListener;
import javax.microedition.media.control.VolumeControl;

public final class k
implements PlayerListener {
    private static boolean var_boolean_a;
    private static Player var_javax_microedition_media_Player_a;
    private static int var_int_a;
    private static int b;
    private static int[] var_int_arr_a;
    private static byte[][] var_byte_arr_arr_a;
    private static k var_k_a;

    private k() {
    }

    public static final void a(byte[] byArray, int n2) {
        for (int i2 = 0; i2 < var_int_arr_a.length; ++i2) {
            if (var_int_arr_a[i2] != n2) continue;
            k.var_byte_arr_arr_a[i2] = null;
            k.var_int_arr_a[i2] = -1;
        }
        byte[][] byArrayArray = new byte[var_byte_arr_arr_a.length + 1][];
        System.arraycopy(var_byte_arr_arr_a, 0, byArrayArray, 0, var_byte_arr_arr_a.length);
        var_byte_arr_arr_a = byArrayArray;
        k.var_byte_arr_arr_a[k.var_byte_arr_arr_a.length - 1] = byArray;
        int[] nArray = new int[var_int_arr_a.length + 1];
        System.arraycopy(var_int_arr_a, 0, nArray, 0, var_int_arr_a.length);
        var_int_arr_a = nArray;
        k.var_int_arr_a[k.var_int_arr_a.length - 1] = n2;
    }

    public static final void a(int n2, int n3) {
        int n4 = -1;
        for (int i2 = 0; i2 < var_int_arr_a.length; ++i2) {
            if (var_int_arr_a[i2] != n2) continue;
            n4 = i2;
            break;
        }
        if (n4 == -1) {
            return;
        }
        k.void_a();
        if (var_boolean_a) {
            try {
                var_javax_microedition_media_Player_a = Manager.createPlayer((InputStream)new ByteArrayInputStream(var_byte_arr_arr_a[n4]), (String)"audio/midi");
                var_javax_microedition_media_Player_a.prefetch();
                var_javax_microedition_media_Player_a.addPlayerListener((PlayerListener)var_k_a);
                VolumeControl volumeControl = (VolumeControl)var_javax_microedition_media_Player_a.getControl("VolumeControl");
                if (volumeControl != null) {
                    volumeControl.setLevel(var_int_a);
                }
                b = n3;
                var_javax_microedition_media_Player_a.start();
                return;
            }
            catch (Exception exception) {}
        }
    }

    public static final void void_a() {
        if (var_boolean_a && var_javax_microedition_media_Player_a != null) {
            try {
                var_javax_microedition_media_Player_a.deallocate();
            }
            catch (Exception exception) {}
            var_javax_microedition_media_Player_a = null;
        }
    }

    public static final void a(boolean bl) {
        if (!bl) {
            k.void_a();
        }
        var_boolean_a = bl;
    }

    public static final boolean boolean_a() {
        return var_boolean_a;
    }

    public final void playerUpdate(Player player, String string, Object object) {
        if (string == "endOfMedia") {
            if (b == -1) {
                try {
                    player.start();
                    return;
                }
                catch (Exception exception) {
                    return;
                }
            }
            if (--b > 0) {
                try {
                    player.start();
                    return;
                }
                catch (Exception exception) {
                    return;
                }
            }
            k.void_a();
        }
    }

    static {
        var_boolean_a = true;
        var_javax_microedition_media_Player_a = null;
        var_int_a = 60;
        b = 0;
        var_int_arr_a = new int[0];
        var_byte_arr_arr_a = new byte[0][];
        var_k_a = new k();
    }
}

