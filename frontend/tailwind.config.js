/** @type {import('tailwindcss').Config} */
module.exports = {
  content: ["./src/**/*.{js,ts,jsx,tsx,mdx}"],
  corePlugins: { preflight: false },
  theme: {
    extend: {
      colors: {
        brand: {
          sky: "#00A8E8",
          ice: "#E6F6FD",
          ink: "#0B2239",
        },
      },
    },
  },
  plugins: [],
};
