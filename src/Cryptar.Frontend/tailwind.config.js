/** @type {import('tailwindcss').Config} */
module.exports = {
  content: [
    "./**/*.{razor,html,cshtml}",
    "./Pages/**/*.razor",
    "./Shared/**/*.razor",
    "./Components/**/*.razor"
  ],
  theme: {
    extend: {
      colors: {
        // Gray scale for institutional UI (labels, secondary text)
        dark: {
          50: '#F9FAFB',    // Almost white
          100: '#F3F4F6',   // Very light gray
          200: '#E5E7EB',   // Light gray
          300: '#D1D5DB',   // Medium light gray
          400: '#9CA3AF',   // Medium gray (secondary text)
          500: '#6B7280',   // Medium dark gray (labels)
          600: '#4B5563',   // Dark gray
          700: '#374151',   // Darker gray
          800: '#1F2937',   // Very dark gray
          900: '#111827',   // Almost black
          950: '#030712',   // Black
        },
        // Coinbase blue accents (institutional)
        accent: {
          50: '#F0F7FF',
          100: '#D6E8FF',
          200: '#99C4FF',
          300: '#66A5FF',
          400: '#3387FF',
          500: '#0052FF', // Coinbase blue (primary)
          600: '#0047D1',
          700: '#003DB8',
          800: '#00339F',
          900: '#002986',
        },
        // Trading colors
        profit: {
          DEFAULT: '#10B981', // Green for positive/buy
          light: '#34D399',
          dark: '#059669',
        },
        loss: {
          DEFAULT: '#EF4444', // Red for negative/sell
          light: '#F87171',
          dark: '#DC2626',
        },
        // Background levels (institutional trading theme)
        surface: {
          base: '#0E1117',                      // Deep gray background (institutional)
          raised: '#12151C',                    // Cards, panels (slightly lighter)
          overlay: '#1A1D26',                   // Hover, active states
          border: 'rgba(255, 255, 255, 0.08)', // Very subtle white border
        },
      },
      fontFamily: {
        sans: ['Inter', '-apple-system', 'BlinkMacSystemFont', '"Segoe UI"', 'Roboto', 'Oxygen', 'Ubuntu', 'Cantarell', 'sans-serif'],
        mono: ['"SF Mono"', 'Monaco', '"Cascadia Code"', '"Roboto Mono"', 'Consolas', '"Courier New"', 'monospace'],
      },
      fontSize: {
        'xs': ['0.75rem', { lineHeight: '1rem' }],
        'sm': ['0.875rem', { lineHeight: '1.25rem' }],
        'base': ['1rem', { lineHeight: '1.5rem' }],
        'lg': ['1.125rem', { lineHeight: '1.75rem' }],
        'xl': ['1.25rem', { lineHeight: '1.75rem' }],
        '2xl': ['1.5rem', { lineHeight: '2rem' }],
      },
      spacing: {
        '4.5': '1.125rem',
        '13': '3.25rem',
        '15': '3.75rem',
      },
      transitionDuration: {
        '150': '150ms',
        '200': '200ms',
      },
      boxShadow: {
        // Soft, institutional shadows (no glows)
        'sm': '0 1px 2px 0 rgba(0, 0, 0, 0.08)',
        'DEFAULT': '0 1px 3px 0 rgba(0, 0, 0, 0.12), 0 1px 2px -1px rgba(0, 0, 0, 0.08)',
        'md': '0 4px 6px -1px rgba(0, 0, 0, 0.12), 0 2px 4px -2px rgba(0, 0, 0, 0.08)',
        'lg': '0 10px 15px -3px rgba(0, 0, 0, 0.15), 0 4px 6px -4px rgba(0, 0, 0, 0.08)',
        'xl': '0 20px 25px -5px rgba(0, 0, 0, 0.18), 0 8px 10px -6px rgba(0, 0, 0, 0.08)',
        '2xl': '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
        // Subtle blue glow for microinteractions only
        'blue-glow': '0 0 8px rgba(0, 82, 255, 0.3)',
      },
      animation: {
        'pulse-subtle': 'pulse 3s cubic-bezier(0.4, 0, 0.6, 1) infinite',
        'pulse-glow': 'pulseGlow 2s cubic-bezier(0.4, 0, 0.6, 1) infinite',
        'fade-in': 'fadeIn 200ms ease-out',
        'fade-in-slow': 'fadeIn 400ms ease-out',
        'slide-up': 'slideUp 200ms ease-out',
        'slide-in-right': 'slideInRight 300ms ease-out',
        'scale-in': 'scaleIn 200ms ease-out',
        'shimmer': 'shimmer 2s linear infinite',
      },
      keyframes: {
        fadeIn: {
          '0%': { opacity: '0' },
          '100%': { opacity: '1' },
        },
        slideUp: {
          '0%': { transform: 'translateY(10px)', opacity: '0' },
          '100%': { transform: 'translateY(0)', opacity: '1' },
        },
        slideInRight: {
          '0%': { transform: 'translateX(20px)', opacity: '0' },
          '100%': { transform: 'translateX(0)', opacity: '1' },
        },
        scaleIn: {
          '0%': { transform: 'scale(0.95)', opacity: '0' },
          '100%': { transform: 'scale(1)', opacity: '1' },
        },
        pulseGlow: {
          '0%, 100%': { boxShadow: '0 0 15px rgba(59, 130, 246, 0.3)' },
          '50%': { boxShadow: '0 0 25px rgba(59, 130, 246, 0.6)' },
        },
        shimmer: {
          '0%': { backgroundPosition: '-1000px 0' },
          '100%': { backgroundPosition: '1000px 0' },
        },
      },
      backdropBlur: {
        xs: '2px',
        sm: '4px',
        md: '8px',
        lg: '12px',
        xl: '16px',
      },
    },
  },
  plugins: [],
}

