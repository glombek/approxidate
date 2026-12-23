import { defineConfig } from "vite";

export default defineConfig({
  build: {
    lib: {
      entry: "src/manifests.ts",
      formats: ["es"],
      fileName: "approxidate",
    },
    outDir: "../wwwroot/App_Plugins/ApproxiDate",
    emptyOutDir: true,
    sourcemap: true,
    rollupOptions: {
      // Provided by the backoffice at runtime
      external: [/^@umbraco/],
    },
  },
});
