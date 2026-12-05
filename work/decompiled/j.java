/*
 * Decompiled with CFR 0.152.
 * 
 * Could not load the following classes:
 *  javax.microedition.lcdui.Display
 *  javax.microedition.lcdui.Displayable
 *  javax.microedition.midlet.MIDlet
 *  javax.microedition.rms.RecordStore
 */
import java.util.Vector;
import javax.microedition.lcdui.Display;
import javax.microedition.lcdui.Displayable;
import javax.microedition.midlet.MIDlet;
import javax.microedition.rms.RecordStore;

public final class j
implements Runnable {
    public static MIDlet var_javax_microedition_midlet_MIDlet_a;
    public static n var_n_a;
    public static m var_m_a;
    public static o var_o_a;
    private static o var_o_b;
    private static int[] var_int_arr_a;
    private final int var_int_b;
    private static Vector var_java_util_Vector_a;
    private static int c;
    private static int d;
    private static int e;
    public static int var_int_a;

    private j(int n2) {
        this.var_int_b = n2;
        new Thread(this).start();
    }

    public static final void void_a(int n2) {
        if ((n2 == 11 || n2 == 12) && var_int_a != 1) {
            return;
        }
        switch (n2) {
            case 1: {
                new j(2);
                return;
            }
            case 3: 
            case 11: {
                if (e == 3) {
                    e = 4;
                    new j(3);
                    return;
                }
                if (e != 6) break;
                e = 4;
                return;
            }
            case 2: 
            case 12: {
                if (e == 2) {
                    var_m_a.void_a(2);
                    e = 3;
                    return;
                }
                if (e != 4) break;
                e = 6;
            }
        }
    }

    public static final int a(int n2, Object object) {
        Object[] objectArray = new Object[3];
        Object[] objectArray2 = objectArray;
        objectArray[0] = new Integer(n2);
        objectArray2[1] = new Integer(++c);
        objectArray2[2] = object;
        var_java_util_Vector_a.addElement(objectArray2);
        return c;
    }

    public static final boolean boolean_a(int n2) {
        return n2 <= d;
    }

    public static final void a(o o2) {
        var_o_b = o2;
    }

    public static final o o_a() {
        return var_o_a;
    }

    public static final void void_a() {
        e = 7;
        new j(4);
    }

    /*
     * WARNING - Removed try catching itself - possible behaviour change.
     * Enabled aggressive block sorting
     * Enabled unnecessary exception pruning
     * Enabled aggressive exception aggregation
     * Converted monitor instructions to comments
     * Lifted jumps to return sites
     */
    public final void run() {
        block45: {
            long l2;
            block46: {
                boolean bl = false;
                try {
                    Object[] objectArray = var_int_arr_a;
                    // MONITORENTER : var_int_arr_a
                    if (var_int_arr_a[this.var_int_b] == 3) {
                        // MONITOREXIT : objectArray
                        return;
                    }
                    j.var_int_arr_a[this.var_int_b] = 2;
                    // MONITOREXIT : objectArray
                    if (this.var_int_b == 2) {
                        var_java_util_Vector_a = new Vector(5);
                        var_n_a = new n();
                        Display.getDisplay((MIDlet)var_javax_microedition_midlet_MIDlet_a).setCurrent((Displayable)var_n_a);
                        o.af = var_n_a.getWidth();
                        o.ag = var_n_a.getHeight();
                        i.void_a();
                        for (int i2 = 0; i2 < 5; ++i2) {
                            j.var_int_arr_a[i2] = 1;
                        }
                        new j(0);
                        new j(1);
                        var_m_a = i.m_a();
                        e = 2;
                        var_m_a.void_a(1);
                        break block45;
                    }
                    if (this.var_int_b == 3) {
                        Thread.sleep(700L);
                        if (e == 4) {
                            e = 5;
                            try {
                                var_m_a.void_a(3);
                            }
                            catch (Throwable throwable) {}
                            e = 2;
                            break block45;
                        }
                        e = 3;
                        break block45;
                    }
                    if (this.var_int_b == 4) {
                        try {
                            objectArray = var_int_arr_a;
                            // MONITORENTER : var_int_arr_a
                            for (int i3 = 0; i3 < 5; ++i3) {
                                if (var_int_arr_a[i3] != 2) continue;
                                j.var_int_arr_a[i3] = 3;
                            }
                            // MONITOREXIT : objectArray
                            try {
                                var_m_a.void_a(4);
                            }
                            catch (Throwable throwable) {}
                            j.var_int_arr_a[4] = 1;
                            boolean bl2 = true;
                            long l3 = System.currentTimeMillis();
                            while (bl2 && System.currentTimeMillis() - l3 < 1500L) {
                                bl2 = false;
                                for (int i4 = 0; i4 < 5; ++i4) {
                                    bl2 = bl2 || var_int_arr_a[i4] != 1;
                                }
                                try {
                                    Thread.sleep(100L);
                                }
                                catch (InterruptedException interruptedException) {}
                            }
                        }
                        catch (Throwable throwable) {}
                        var_javax_microedition_midlet_MIDlet_a.notifyDestroyed();
                        break block45;
                    }
                    if (this.var_int_b == 0) {
                        l2 = System.currentTimeMillis();
                        break block46;
                    }
                    if (this.var_int_b != 1) break block45;
                    while (var_int_arr_a[this.var_int_b] == 2) {
                        while (e == 3) {
                            try {
                                Thread.sleep(100L);
                            }
                            catch (InterruptedException interruptedException) {}
                        }
                        if (!var_java_util_Vector_a.isEmpty()) {
                            objectArray = (Object[])var_java_util_Vector_a.firstElement();
                            var_java_util_Vector_a.removeElementAt(0);
                            try {
                                i.a(objectArray[0], objectArray[2]);
                            }
                            catch (Throwable throwable) {}
                            d = objectArray[1];
                        }
                        Thread.sleep(1L);
                    }
                    break block45;
                }
                catch (Throwable throwable) {
                    if (var_int_arr_a[this.var_int_b] != 2 || this.var_int_b != 0 && this.var_int_b != 1) break block45;
                    try {
                        Thread.sleep(200L);
                    }
                    catch (InterruptedException interruptedException) {}
                    new j(this.var_int_b);
                    return;
                }
            }
            while (var_int_arr_a[this.var_int_b] == 2) {
                while (e == 3) {
                    try {
                        Thread.sleep(100L);
                    }
                    catch (InterruptedException interruptedException) {}
                }
                if (var_o_a != null) {
                    var_n_a.repaint();
                    var_n_a.serviceRepaints();
                    long l4 = System.currentTimeMillis() - l2;
                    if (l4 > 500L) {
                        l4 = 500L;
                    }
                    l2 = System.currentTimeMillis();
                    var_o_a.void_e((int)l4);
                } else {
                    l2 = System.currentTimeMillis();
                }
                if (var_o_a != var_o_b) {
                    var_o_a = var_o_b;
                    for (int i5 = 0; i5 < 2; ++i5) {
                        var_n_a.a(var_o_a != null ? j.var_o_a.a[i5] : null, i5);
                    }
                    o o2 = var_o_a;
                    if (o2 != null) {
                        j.var_n_a.var_int_a = o2.ah;
                        o2.T();
                    }
                }
                Thread.sleep(1L);
            }
        }
        int[] nArray = var_int_arr_a;
        // MONITORENTER : var_int_arr_a
        j.var_int_arr_a[this.var_int_b] = 1;
        // MONITOREXIT : nArray
    }

    /*
     * Enabled aggressive block sorting
     * Enabled unnecessary exception pruning
     * Enabled aggressive exception aggregation
     */
    public static final byte[] byte_arr_a(String string) throws Exception {
        byte[] byArray;
        RecordStore recordStore = null;
        try {
            recordStore = RecordStore.openRecordStore((String)string, (boolean)false);
            if (recordStore == null) throw new NullPointerException();
            if (recordStore.getNumRecords() < 1) {
                throw new NullPointerException();
            }
            byArray = recordStore.getRecord(1);
        }
        catch (Exception exception) {
            try {
                Exception exception2 = exception;
                throw exception;
            }
            catch (Throwable throwable) {
                try {
                    if (recordStore == null) throw throwable;
                    recordStore.closeRecordStore();
                    throw throwable;
                }
                catch (Exception exception2) {}
                throw throwable;
            }
        }
        try {
            if (recordStore == null) return byArray;
            recordStore.closeRecordStore();
            return byArray;
        }
        catch (Exception exception) {
            return byArray;
        }
    }

    /*
     * Enabled aggressive block sorting
     * Enabled unnecessary exception pruning
     * Enabled aggressive exception aggregation
     */
    public static final void a(byte[] byArray, String string) throws Exception {
        RecordStore recordStore = null;
        try {
            recordStore = RecordStore.openRecordStore((String)string, (boolean)true);
            if (recordStore.getNumRecords() < 1) {
                recordStore.addRecord(null, 0, 0);
            }
            recordStore.setRecord(1, byArray, 0, byArray.length);
        }
        catch (Exception exception) {
            try {
                Exception exception2 = exception;
                throw exception;
            }
            catch (Throwable throwable) {
                try {
                    if (recordStore == null) throw throwable;
                    recordStore.closeRecordStore();
                    throw throwable;
                }
                catch (Exception exception2) {}
                throw throwable;
            }
        }
        try {
            if (recordStore == null) return;
            recordStore.closeRecordStore();
            return;
        }
        catch (Exception exception) {}
    }

    public static final void void_a(String string) {
        try {
            RecordStore.deleteRecordStore((String)string);
            return;
        }
        catch (Exception exception) {
            return;
        }
    }

    static {
        var_o_a = null;
        var_o_b = null;
        var_int_arr_a = new int[5];
        c = 0;
        d = 0;
        e = 1;
        var_int_a = 1;
    }
}

