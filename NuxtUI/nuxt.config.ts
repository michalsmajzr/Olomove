export default defineNuxtConfig({
  modules: [
    '@nuxt/eslint',
    '@nuxt/ui'
  ],

  devtools: {
    enabled: process.env.NODE_ENV !== 'production'
  },

  css: ['~/assets/css/main.css'],

  ui: {
    colorMode: false
  },

  runtimeConfig: {
    apiProxyTarget: process.env.NODE_ENV === 'production'
      ? 'http://localhost:5000'
      : 'http://localhost:5147',
    public: {
      apiBase: ''
    }
  },

  // Home content comes from the live database, not from the image build.

  compatibilityDate: '2026-06-30',

  eslint: {
    config: {
      stylistic: {
        commaDangle: 'never',
        braceStyle: '1tbs'
      }
    }
  },

  icon: {
    clientBundle: {
      scan: true,
      icons: [
        'lucide:arrow-left',
        'lucide:circle-user-round',
        'lucide:eye',
        'lucide:eye-off',
        'lucide:instagram',
        'lucide:log-in',
        'lucide:log-out',
        'lucide:menu',
        'lucide:user-round-plus',
        'lucide:save',
        'simple-icons:facebook',
        'simple-icons:google',
        'lucide:x'
      ]
    }
  }
})
