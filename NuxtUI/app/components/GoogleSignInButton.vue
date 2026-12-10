<script setup lang="ts">
defineProps<{ signup?: boolean, link?: boolean }>()
</script>

<template>
  <ExternalSignInButton
    provider="google"
    :signup="signup"
    :link="link"
  />
</template>
