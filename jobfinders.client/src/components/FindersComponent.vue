<script setup>
import Checkbox from "primevue/checkbox";

const props = defineProps({
  finders: {
    type: Array,
    default: () => [],
  },
  disabled: {
    type: Boolean,
    default: false,
  },
  postfix: {
    type: String,
    default: "",
  },
});

const emit = defineEmits(["checkFinder"]);
</script>
<template>
  <div class="finder-options">
    <div
      class="finder-option"
      v-for="(finder, index) in props.finders"
      :key="index"
    >
      <div class="logo">
        <label :for="finder.source + postfix">
          <img v-bind:src="finder.img" :alt="finder.source" />
        </label>
      </div>

      <Checkbox
        :disabled="props.disabled"
        @update:modelValue="emit('checkFinder', finder, $event)"
        :binary="true"
        :modelValue="finder.active"
        :inputId="finder.source + postfix"
      />
    </div>
  </div>
</template>

<style scoped>
.finder-options {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(110px, 1fr));
  gap: 14px;
  padding: 10px;
}

.logo {
  align-content: center;
  text-align: end;
  width: 60px;

  img {
    max-height: 20px;
    max-width: 60px;
  }
}

.finder-option {
  display: flex;
  gap: 15px;
}
</style>
