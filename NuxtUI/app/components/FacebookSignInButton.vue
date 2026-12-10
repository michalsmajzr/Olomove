<script setup lang="ts">
defineProps<{ signup?: boolean, link?: boolean }>()
</script>

<template>
  <ExternalSignInButton
    provider="facebook"
    :signup="signup"
    :link="link"
  />
</template>
