using System;
using System.Runtime.InteropServices;
using System.Text;

namespace NvUnlockView
{
    public static class TensorBench
    {
        private const int CU_DEVICE_ATTRIBUTE_MULTIPROCESSOR_COUNT = 16;
        private const int CU_DEVICE_ATTRIBUTE_PCI_BUS_ID = 33;
        private const int CU_DEVICE_ATTRIBUTE_PCI_DEVICE_ID = 34;
        private const int CU_DEVICE_ATTRIBUTE_COMPUTE_CAPABILITY_MAJOR = 75;
        private const int CU_DEVICE_ATTRIBUTE_COMPUTE_CAPABILITY_MINOR = 76;

        private const int CU_JIT_ERROR_LOG_BUFFER = 5;
        private const int CU_JIT_ERROR_LOG_BUFFER_SIZE_BYTES = 6;

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuInit(uint flags);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuDeviceGetCount(out int count);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuDeviceGet(out int device, int ordinal);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuDeviceGetAttribute(out int pi, int attrib, int dev);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuCtxCreate_v2(out IntPtr ctx, uint flags, int dev);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuCtxDestroy_v2(IntPtr ctx);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuModuleLoadDataEx(out IntPtr mod, byte[] image, uint numOpt, int[] opts, IntPtr[] optVals);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuModuleUnload(IntPtr mod);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        private static extern int cuModuleGetFunction(out IntPtr func, IntPtr mod, string name);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuMemAlloc_v2(out ulong dptr, UIntPtr bytes);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuMemFree_v2(ulong dptr);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuEventCreate(out IntPtr ev, uint flags);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuEventDestroy_v2(IntPtr ev);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuEventRecord(IntPtr ev, IntPtr stream);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuEventSynchronize(IntPtr ev);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuEventElapsedTime(out float ms, IntPtr start, IntPtr end);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuLaunchKernel(IntPtr f, uint gx, uint gy, uint gz, uint bx, uint by, uint bz, uint shared, IntPtr stream, IntPtr[] kernelParams, IntPtr extra);

        [DllImport("nvcuda.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int cuCtxSynchronize();

        private static readonly object BenchLock = new object();

        // Ampere / Ada / Hopper / Blackwell (sm_80+): m16n8k16 = 4096 FLOPs per warp per MMA
        private const string PtxSm80 = @"
.version 7.0
.target sm_80
.address_size 64

.visible .entry bench_fp16_acc_fp32(.param .u64 out_ptr, .param .u32 iters) {
    .reg .pred %p<2>;
    .reg .b32 %r<24>;
    .reg .b64 %rd<4>;
    .reg .f32 %c<16>;
    ld.param.u64 %rd0, [out_ptr];
    ld.param.u32 %r0, [iters];
    mov.u32 %r1, %tid.x;
    mov.u32 %r2, %ctaid.x;
    mad.lo.u32 %r3, %r2, 256, %r1;
    mov.b32 %r4, 0x34003400;
    mov.b32 %r5, 0x34003400;
    mov.b32 %r6, 0x34003400;
    mov.b32 %r7, 0x34003400;
    mov.b32 %r8, 0x34003400;
    mov.b32 %r9, 0x34003400;
    mov.f32 %c0, 0.0; mov.f32 %c1, 0.0; mov.f32 %c2, 0.0; mov.f32 %c3, 0.0;
    mov.f32 %c4, 0.0; mov.f32 %c5, 0.0; mov.f32 %c6, 0.0; mov.f32 %c7, 0.0;
    mov.f32 %c8, 0.0; mov.f32 %c9, 0.0; mov.f32 %c10, 0.0; mov.f32 %c11, 0.0;
    mov.f32 %c12, 0.0; mov.f32 %c13, 0.0; mov.f32 %c14, 0.0; mov.f32 %c15, 0.0;
    mov.u32 %r10, 0;
L_LOOP32:
    setp.ge.u32 %p0, %r10, %r0;
    @%p0 bra L_DONE32;
    mma.sync.aligned.m16n8k16.row.col.f32.f16.f16.f32 {%c0,%c1,%c2,%c3}, {%r4,%r5,%r6,%r7}, {%r8,%r9}, {%c0,%c1,%c2,%c3};
    mma.sync.aligned.m16n8k16.row.col.f32.f16.f16.f32 {%c4,%c5,%c6,%c7}, {%r4,%r5,%r6,%r7}, {%r8,%r9}, {%c4,%c5,%c6,%c7};
    mma.sync.aligned.m16n8k16.row.col.f32.f16.f16.f32 {%c8,%c9,%c10,%c11}, {%r4,%r5,%r6,%r7}, {%r8,%r9}, {%c8,%c9,%c10,%c11};
    mma.sync.aligned.m16n8k16.row.col.f32.f16.f16.f32 {%c12,%c13,%c14,%c15}, {%r4,%r5,%r6,%r7}, {%r8,%r9}, {%c12,%c13,%c14,%c15};
    mma.sync.aligned.m16n8k16.row.col.f32.f16.f16.f32 {%c0,%c1,%c2,%c3}, {%r4,%r5,%r6,%r7}, {%r8,%r9}, {%c0,%c1,%c2,%c3};
    mma.sync.aligned.m16n8k16.row.col.f32.f16.f16.f32 {%c4,%c5,%c6,%c7}, {%r4,%r5,%r6,%r7}, {%r8,%r9}, {%c4,%c5,%c6,%c7};
    mma.sync.aligned.m16n8k16.row.col.f32.f16.f16.f32 {%c8,%c9,%c10,%c11}, {%r4,%r5,%r6,%r7}, {%r8,%r9}, {%c8,%c9,%c10,%c11};
    mma.sync.aligned.m16n8k16.row.col.f32.f16.f16.f32 {%c12,%c13,%c14,%c15}, {%r4,%r5,%r6,%r7}, {%r8,%r9}, {%c12,%c13,%c14,%c15};
    add.u32 %r10, %r10, 1;
    bra L_LOOP32;
L_DONE32:
    add.f32 %c0, %c0, %c4;
    add.f32 %c8, %c8, %c12;
    add.f32 %c0, %c0, %c8;
    setp.eq.u32 %p1, %r3, 0;
    @%p1 st.global.f32 [%rd0], %c0;
    ret;
}

.visible .entry bench_fp16_acc_fp16(.param .u64 out_ptr, .param .u32 iters) {
    .reg .pred %p<2>;
    .reg .b32 %r<24>;
    .reg .b64 %rd<4>;
    .reg .b32 %h<16>;
    ld.param.u64 %rd0, [out_ptr];
    ld.param.u32 %r0, [iters];
    mov.u32 %r1, %tid.x;
    mov.u32 %r2, %ctaid.x;
    mad.lo.u32 %r3, %r2, 256, %r1;
    mov.b32 %r4, 0x34003400;
    mov.b32 %r5, 0x34003400;
    mov.b32 %r6, 0x34003400;
    mov.b32 %r7, 0x34003400;
    mov.b32 %r8, 0x34003400;
    mov.b32 %r9, 0x34003400;
    mov.b32 %h0, 0; mov.b32 %h1, 0;
    mov.b32 %h2, 0; mov.b32 %h3, 0;
    mov.b32 %h4, 0; mov.b32 %h5, 0;
    mov.b32 %h6, 0; mov.b32 %h7, 0;
    mov.u32 %r10, 0;
L_LOOP16:
    setp.ge.u32 %p0, %r10, %r0;
    @%p0 bra L_DONE16;
    mma.sync.aligned.m16n8k16.row.col.f16.f16.f16.f16 {%h0,%h1}, {%r4,%r5,%r6,%r7}, {%r8,%r9}, {%h0,%h1};
    mma.sync.aligned.m16n8k16.row.col.f16.f16.f16.f16 {%h2,%h3}, {%r4,%r5,%r6,%r7}, {%r8,%r9}, {%h2,%h3};
    mma.sync.aligned.m16n8k16.row.col.f16.f16.f16.f16 {%h4,%h5}, {%r4,%r5,%r6,%r7}, {%r8,%r9}, {%h4,%h5};
    mma.sync.aligned.m16n8k16.row.col.f16.f16.f16.f16 {%h6,%h7}, {%r4,%r5,%r6,%r7}, {%r8,%r9}, {%h6,%h7};
    mma.sync.aligned.m16n8k16.row.col.f16.f16.f16.f16 {%h0,%h1}, {%r4,%r5,%r6,%r7}, {%r8,%r9}, {%h0,%h1};
    mma.sync.aligned.m16n8k16.row.col.f16.f16.f16.f16 {%h2,%h3}, {%r4,%r5,%r6,%r7}, {%r8,%r9}, {%h2,%h3};
    mma.sync.aligned.m16n8k16.row.col.f16.f16.f16.f16 {%h4,%h5}, {%r4,%r5,%r6,%r7}, {%r8,%r9}, {%h4,%h5};
    mma.sync.aligned.m16n8k16.row.col.f16.f16.f16.f16 {%h6,%h7}, {%r4,%r5,%r6,%r7}, {%r8,%r9}, {%h6,%h7};
    add.u32 %r10, %r10, 1;
    bra L_LOOP16;
L_DONE16:
    xor.b32 %h0, %h0, %h2;
    xor.b32 %h4, %h4, %h6;
    xor.b32 %h0, %h0, %h4;
    setp.eq.u32 %p1, %r3, 0;
    @%p1 st.global.u32 [%rd0], %h0;
    ret;
}
";

        // Turing TU10x (sm_75): m16n8k8 = 2048 FLOPs per warp per MMA
        private const string PtxSm75 = @"
.version 6.5
.target sm_75
.address_size 64

.visible .entry bench_fp16_acc_fp32(.param .u64 out_ptr, .param .u32 iters) {
    .reg .pred %p<2>;
    .reg .b32 %r<16>;
    .reg .b64 %rd<4>;
    .reg .f32 %c<16>;
    ld.param.u64 %rd0, [out_ptr];
    ld.param.u32 %r0, [iters];
    mov.u32 %r1, %tid.x;
    mov.u32 %r2, %ctaid.x;
    mad.lo.u32 %r3, %r2, 256, %r1;
    mov.b32 %r4, 0x34003400;
    mov.b32 %r5, 0x34003400;
    mov.b32 %r8, 0x34003400;
    mov.f32 %c0, 0.0; mov.f32 %c1, 0.0; mov.f32 %c2, 0.0; mov.f32 %c3, 0.0;
    mov.f32 %c4, 0.0; mov.f32 %c5, 0.0; mov.f32 %c6, 0.0; mov.f32 %c7, 0.0;
    mov.f32 %c8, 0.0; mov.f32 %c9, 0.0; mov.f32 %c10, 0.0; mov.f32 %c11, 0.0;
    mov.f32 %c12, 0.0; mov.f32 %c13, 0.0; mov.f32 %c14, 0.0; mov.f32 %c15, 0.0;
    mov.u32 %r10, 0;
L_LOOP32:
    setp.ge.u32 %p0, %r10, %r0;
    @%p0 bra L_DONE32;
    mma.sync.aligned.m16n8k8.row.col.f32.f16.f16.f32 {%c0,%c1,%c2,%c3}, {%r4,%r5}, {%r8}, {%c0,%c1,%c2,%c3};
    mma.sync.aligned.m16n8k8.row.col.f32.f16.f16.f32 {%c4,%c5,%c6,%c7}, {%r4,%r5}, {%r8}, {%c4,%c5,%c6,%c7};
    mma.sync.aligned.m16n8k8.row.col.f32.f16.f16.f32 {%c8,%c9,%c10,%c11}, {%r4,%r5}, {%r8}, {%c8,%c9,%c10,%c11};
    mma.sync.aligned.m16n8k8.row.col.f32.f16.f16.f32 {%c12,%c13,%c14,%c15}, {%r4,%r5}, {%r8}, {%c12,%c13,%c14,%c15};
    mma.sync.aligned.m16n8k8.row.col.f32.f16.f16.f32 {%c0,%c1,%c2,%c3}, {%r4,%r5}, {%r8}, {%c0,%c1,%c2,%c3};
    mma.sync.aligned.m16n8k8.row.col.f32.f16.f16.f32 {%c4,%c5,%c6,%c7}, {%r4,%r5}, {%r8}, {%c4,%c5,%c6,%c7};
    mma.sync.aligned.m16n8k8.row.col.f32.f16.f16.f32 {%c8,%c9,%c10,%c11}, {%r4,%r5}, {%r8}, {%c8,%c9,%c10,%c11};
    mma.sync.aligned.m16n8k8.row.col.f32.f16.f16.f32 {%c12,%c13,%c14,%c15}, {%r4,%r5}, {%r8}, {%c12,%c13,%c14,%c15};
    add.u32 %r10, %r10, 1;
    bra L_LOOP32;
L_DONE32:
    add.f32 %c0, %c0, %c4;
    add.f32 %c8, %c8, %c12;
    add.f32 %c0, %c0, %c8;
    setp.eq.u32 %p1, %r3, 0;
    @%p1 st.global.f32 [%rd0], %c0;
    ret;
}

.visible .entry bench_fp16_acc_fp16(.param .u64 out_ptr, .param .u32 iters) {
    .reg .pred %p<2>;
    .reg .b32 %r<16>;
    .reg .b64 %rd<4>;
    .reg .b32 %h<16>;
    ld.param.u64 %rd0, [out_ptr];
    ld.param.u32 %r0, [iters];
    mov.u32 %r1, %tid.x;
    mov.u32 %r2, %ctaid.x;
    mad.lo.u32 %r3, %r2, 256, %r1;
    mov.b32 %r4, 0x34003400;
    mov.b32 %r5, 0x34003400;
    mov.b32 %r8, 0x34003400;
    mov.b32 %h0, 0; mov.b32 %h1, 0;
    mov.b32 %h2, 0; mov.b32 %h3, 0;
    mov.b32 %h4, 0; mov.b32 %h5, 0;
    mov.b32 %h6, 0; mov.b32 %h7, 0;
    mov.u32 %r10, 0;
L_LOOP16:
    setp.ge.u32 %p0, %r10, %r0;
    @%p0 bra L_DONE16;
    mma.sync.aligned.m16n8k8.row.col.f16.f16.f16.f16 {%h0,%h1}, {%r4,%r5}, {%r8}, {%h0,%h1};
    mma.sync.aligned.m16n8k8.row.col.f16.f16.f16.f16 {%h2,%h3}, {%r4,%r5}, {%r8}, {%h2,%h3};
    mma.sync.aligned.m16n8k8.row.col.f16.f16.f16.f16 {%h4,%h5}, {%r4,%r5}, {%r8}, {%h4,%h5};
    mma.sync.aligned.m16n8k8.row.col.f16.f16.f16.f16 {%h6,%h7}, {%r4,%r5}, {%r8}, {%h6,%h7};
    mma.sync.aligned.m16n8k8.row.col.f16.f16.f16.f16 {%h0,%h1}, {%r4,%r5}, {%r8}, {%h0,%h1};
    mma.sync.aligned.m16n8k8.row.col.f16.f16.f16.f16 {%h2,%h3}, {%r4,%r5}, {%r8}, {%h2,%h3};
    mma.sync.aligned.m16n8k8.row.col.f16.f16.f16.f16 {%h4,%h5}, {%r4,%r5}, {%r8}, {%h4,%h5};
    mma.sync.aligned.m16n8k8.row.col.f16.f16.f16.f16 {%h6,%h7}, {%r4,%r5}, {%r8}, {%h6,%h7};
    add.u32 %r10, %r10, 1;
    bra L_LOOP16;
L_DONE16:
    xor.b32 %h0, %h0, %h2;
    xor.b32 %h4, %h4, %h6;
    xor.b32 %h0, %h0, %h4;
    setp.eq.u32 %p1, %r3, 0;
    @%p1 st.global.u32 [%rd0], %h0;
    ret;
}
";

        public static bool IsSupportedGpu(MergedGpuStatus gpu)
        {
            if (gpu == null || gpu.Live == null) return false;
            if (!gpu.Live.CudaProbed || !gpu.HasRtAndTensorHardware) return false;
            return gpu.Live.CcMajor >= 8 || (gpu.Live.CcMajor == 7 && gpu.Live.CcMinor >= 5);
        }

        private static double MeasureKernel(IntPtr func, ulong dOut, int blocks, int threads, uint warmupIters, uint iters, double flopsPerMma, out float elapsedMs, out int errCode)
        {
            elapsedMs = 0f;
            errCode = 0;
            IntPtr pOut = Marshal.AllocHGlobal(8);
            IntPtr pIters = Marshal.AllocHGlobal(4);
            IntPtr ev0 = IntPtr.Zero;
            IntPtr ev1 = IntPtr.Zero;
            try
            {
                Marshal.WriteInt64(pOut, (long)dOut);
                IntPtr[] args = new IntPtr[] { pOut, pIters };

                // Warmup pass so WDDM/idle GPUs exit P8 and settle at boost clock before timing
                Marshal.WriteInt32(pIters, (int)warmupIters);
                errCode = cuLaunchKernel(func, (uint)blocks, 1, 1, (uint)threads, 1, 1, 0, IntPtr.Zero, args, IntPtr.Zero);
                if (errCode != 0) return 0.0;
                errCode = cuCtxSynchronize();
                if (errCode != 0) return 0.0;

                errCode = cuEventCreate(out ev0, 0);
                if (errCode != 0) return 0.0;
                errCode = cuEventCreate(out ev1, 0);
                if (errCode != 0) return 0.0;

                uint runIters = iters;
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    Marshal.WriteInt32(pIters, (int)runIters);
                    errCode = cuEventRecord(ev0, IntPtr.Zero);
                    if (errCode != 0) return 0.0;
                    errCode = cuLaunchKernel(func, (uint)blocks, 1, 1, (uint)threads, 1, 1, 0, IntPtr.Zero, args, IntPtr.Zero);
                    if (errCode != 0) return 0.0;
                    errCode = cuEventRecord(ev1, IntPtr.Zero);
                    if (errCode != 0) return 0.0;
                    errCode = cuEventSynchronize(ev1);
                    if (errCode != 0) return 0.0;
                    errCode = cuEventElapsedTime(out elapsedMs, ev0, ev1);
                    if (errCode != 0) return 0.0;

                    if (elapsedMs >= 25.0f || attempt == 1) break;
                    runIters = runIters * 2U;
                }

                if (elapsedMs <= 0.0f) return 0.0;
                double totalFlops = (double)blocks * (threads / 32.0) * (double)runIters * 8.0 * flopsPerMma;
                return totalFlops / (elapsedMs * 1e-3) / 1e12;
            }
            finally
            {
                if (ev0 != IntPtr.Zero) try { cuEventDestroy_v2(ev0); } catch { }
                if (ev1 != IntPtr.Zero) try { cuEventDestroy_v2(ev1); } catch { }
                Marshal.FreeHGlobal(pOut);
                Marshal.FreeHGlobal(pIters);
            }
        }

        public static TensorBenchResult RunForBdf(string targetBdf)
        {
            var res = new TensorBenchResult { Bdf = HardwareProbe.NormalizeBdf(targetBdf) };
            if (string.IsNullOrEmpty(res.Bdf))
            {
                res.ErrorMessage = "Empty PCI BDF";
                return res;
            }

            try
            {
                lock (BenchLock)
                {
                    int rc = cuInit(0);
                    if (rc != 0)
                    {
                        res.ErrorMessage = "cuInit failed (" + rc + ")";
                        return res;
                    }

                    int count = 0;
                    rc = cuDeviceGetCount(out count);
                    if (rc != 0 || count <= 0)
                    {
                        res.ErrorMessage = "No CUDA device (" + rc + ")";
                        return res;
                    }

                    int matchedDev = -1;
                    int sm = 0, maj = 0, min = 0;
                    for (int i = 0; i < count; i++)
                    {
                        int dev;
                        if (cuDeviceGet(out dev, i) != 0) continue;
                        int bus = 0, slot = 0;
                        cuDeviceGetAttribute(out bus, CU_DEVICE_ATTRIBUTE_PCI_BUS_ID, dev);
                        cuDeviceGetAttribute(out slot, CU_DEVICE_ATTRIBUTE_PCI_DEVICE_ID, dev);
                        string bdf = string.Format("{0:x2}:{1:x2}.0", bus, slot);
                        if (string.Equals(bdf, res.Bdf, StringComparison.OrdinalIgnoreCase))
                        {
                            matchedDev = dev;
                            cuDeviceGetAttribute(out sm, CU_DEVICE_ATTRIBUTE_MULTIPROCESSOR_COUNT, dev);
                            cuDeviceGetAttribute(out maj, CU_DEVICE_ATTRIBUTE_COMPUTE_CAPABILITY_MAJOR, dev);
                            cuDeviceGetAttribute(out min, CU_DEVICE_ATTRIBUTE_COMPUTE_CAPABILITY_MINOR, dev);
                            break;
                        }
                    }

                    if (matchedDev < 0)
                    {
                        res.ErrorMessage = "CUDA device not found for BDF " + res.Bdf;
                        return res;
                    }

                    bool isSm80 = maj >= 8;
                    bool isSm75 = maj == 7 && min >= 5;
                    if (!isSm80 && !isSm75)
                    {
                        res.ErrorMessage = string.Format("Unsupported CC {0}.{1}", maj, min);
                        return res;
                    }

                    string ptx = isSm80 ? PtxSm80 : PtxSm75;
                    res.ArchUsed = isSm80 ? "sm_80" : "sm_75";
                    uint warmupIters = isSm80 ? 8192U : 16384U;
                    uint baseIters = isSm80 ? 4096U : 8192U;
                    double flopsPerMma = isSm80 ? 4096.0 : 2048.0;

                    IntPtr ctx = IntPtr.Zero;
                    IntPtr mod = IntPtr.Zero;
                    ulong dOut = 0;
                    try
                    {
                        rc = cuCtxCreate_v2(out ctx, 0, matchedDev);
                        if (rc != 0)
                        {
                            res.ErrorMessage = "cuCtxCreate failed (" + rc + ")";
                            return res;
                        }

                        byte[] ptxBytes = Encoding.ASCII.GetBytes(ptx + "\0");
                        byte[] errBuf = new byte[4096];
                        GCHandle hErr = GCHandle.Alloc(errBuf, GCHandleType.Pinned);
                        try
                        {
                            int[] opts = new int[] { CU_JIT_ERROR_LOG_BUFFER, CU_JIT_ERROR_LOG_BUFFER_SIZE_BYTES };
                            IntPtr[] vals = new IntPtr[] { hErr.AddrOfPinnedObject(), (IntPtr)errBuf.Length };
                            rc = cuModuleLoadDataEx(out mod, ptxBytes, 2, opts, vals);
                        }
                        finally
                        {
                            hErr.Free();
                        }

                        if (rc != 0)
                        {
                            string log = Encoding.ASCII.GetString(errBuf).TrimEnd('\0').Trim();
                            res.ErrorMessage = string.Format("PTX load failed ({0}){1}", rc, string.IsNullOrEmpty(log) ? "" : ": " + log);
                            return res;
                        }

                        IntPtr f32, f16;
                        rc = cuModuleGetFunction(out f32, mod, "bench_fp16_acc_fp32");
                        if (rc != 0) { res.ErrorMessage = "cuModuleGetFunction fp32 failed (" + rc + ")"; return res; }
                        rc = cuModuleGetFunction(out f16, mod, "bench_fp16_acc_fp16");
                        if (rc != 0) { res.ErrorMessage = "cuModuleGetFunction fp16 failed (" + rc + ")"; return res; }

                        rc = cuMemAlloc_v2(out dOut, (UIntPtr)64);
                        if (rc != 0) { res.ErrorMessage = "cuMemAlloc failed (" + rc + ")"; return res; }

                        int blocks = Math.Max(1, sm) * 4;
                        float ms32, ms16;
                        int e32, e16;
                        double tf32 = MeasureKernel(f32, dOut, blocks, 256, warmupIters, baseIters, flopsPerMma, out ms32, out e32);
                        if (e32 != 0 || tf32 <= 0.0)
                        {
                            res.ErrorMessage = "FP16->FP32 kernel failed (" + e32 + ")";
                            return res;
                        }

                        double tf16 = MeasureKernel(f16, dOut, blocks, 256, warmupIters, baseIters, flopsPerMma, out ms16, out e16);
                        if (e16 != 0 || tf16 <= 0.0)
                        {
                            res.ErrorMessage = "FP16->FP16 kernel failed (" + e16 + ")";
                            return res;
                        }

                        res.Fp16AccFp32Tflops = tf32;
                        res.Fp16AccFp16Tflops = tf16;
                        res.ElapsedMs = ms32 + ms16;
                        res.Success = true;
                        return res;
                    }
                    finally
                    {
                        if (dOut != 0) try { cuMemFree_v2(dOut); } catch { }
                        if (mod != IntPtr.Zero) try { cuModuleUnload(mod); } catch { }
                        if (ctx != IntPtr.Zero) try { cuCtxDestroy_v2(ctx); } catch { }
                    }
                }
            }
            catch (DllNotFoundException)
            {
                res.ErrorMessage = "nvcuda.dll not found";
                return res;
            }
            catch (Exception ex)
            {
                res.ErrorMessage = ex.Message;
                return res;
            }
        }
    }
}
