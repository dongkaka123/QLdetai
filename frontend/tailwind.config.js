/** @type {import('tailwindcss').Config} */
export default {
  content: ['./index.html', './src/**/*.{js,ts,jsx,tsx}'],
  theme: {
    extend: {
      fontFamily: {
        sans: ['Inter', 'Segoe UI', 'system-ui', '-apple-system', 'sans-serif'],
        display: ['Montserrat', 'Inter', 'sans-serif'],
      },
      colors: {
        mta: {
          50: '#f0fdf4',
          100: '#dcfce7',
          border: '#E6EFEB',
          500: '#087347',
          600: '#075d3d',
          700: '#064932',
          800: '#005F37',
          900: '#042f21',
          950: '#021f16',
          gold: '#fcbb00',
          goldWarm: '#FFB938',
          goldSoft: '#FFEED0',
          navy: '#022c69',
        },
        navy: {
          700: '#087347',
          800: '#075d3d',
          900: '#042f21',
        },
      },
    },
  },
  plugins: [],
};
