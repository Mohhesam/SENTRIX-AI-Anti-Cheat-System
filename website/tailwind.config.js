/** @type {import('tailwindcss').Config} */
module.exports = {
  content: ['./src/**/*.{ts,tsx}'],
  theme: {
    extend: {
      colors: {
        page: '#0b0f14',
        panel: '#121820',
        line: '#24303c',
        ink: '#e6ebf0',
        muted: '#93a1af',
        clean: '#3ddc84',
        warning: '#f5b83d',
        danger: '#ff6b6b',
      },
    },
  },
  plugins: [],
}
